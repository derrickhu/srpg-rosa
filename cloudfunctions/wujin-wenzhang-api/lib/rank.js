/**
 * 纹章荣耀榜（/rank/submit · /rank/list · /rank/like）
 * 集合名：${GAME_KEY}_rank
 */

const { httpError } = require('./http');
const { requireUser } = require('./auth');
const { collection, getDb } = require('./db');

function sanitizeInt(v, min = 0, max = 999999999) {
  const n = Math.floor(Number(v) || 0);
  return Math.max(min, Math.min(max, n));
}

async function handleRankSubmit(req) {
  const { userId, platform } = requireUser(req);
  const body = req.body || {};
  const col = collection('rank', platform);
  const now = Date.now();

  const lineup = Array.isArray(body.lineup) ? body.lineup.slice(0, 4).map((x) => sanitizeInt(x, 0, 64)) : [];
  const lineupLv = Array.isArray(body.lineupLv) ? body.lineupLv.slice(0, 4).map((x) => sanitizeInt(x, 1, 99)) : [];
  const name = String(body.name || '纹章团长').trim().slice(0, 16) || '纹章团长';
  const avatar = String(body.avatar || '').trim().slice(0, 512);

  const next = {
    userId,
    platform,
    name,
    avatar,
    cleared: sanitizeInt(body.cleared, 0, 999),
    stars: sanitizeInt(body.stars, 0, 9999),
    power: sanitizeInt(body.power, 0, 999999999),
    hero: sanitizeInt(body.hero, 0, 64),
    lordLv: sanitizeInt(body.lordLv, 1, 999),
    equipSum: sanitizeInt(body.equipSum, 0, 9999),
    lineup,
    lineupLv,
    updatedAt: now,
  };

  const existing = await col.where({ userId }).limit(1).get();
  const doc = existing && Array.isArray(existing.data) && existing.data[0];
  if (!doc) {
    await col.add({ ...next, likes: 0, createdAt: now });
  } else {
    await col.doc(doc._id).update({
      ...next,
      cleared: Math.max(doc.cleared || 0, next.cleared),
      stars: Math.max(doc.stars || 0, next.stars),
      power: Math.max(doc.power || 0, next.power),
    });
  }
  return { userId, updatedAt: now };
}

async function handleRankList(req) {
  const { userId, platform } = requireUser(req);
  const body = req.body || {};
  const board = body.board === 'power' ? 'power' : 'stage';
  const col = collection('rank', platform);

  let q = col;
  if (board === 'power') {
    q = q.orderBy('power', 'desc').orderBy('cleared', 'desc');
  } else {
    q = q.orderBy('cleared', 'desc').orderBy('stars', 'desc').orderBy('power', 'desc');
  }

  const topRes = await q.limit(50).get();
  const list = (topRes && Array.isArray(topRes.data) ? topRes.data : []).map((row) => ({
    userId: row.userId || '',
    name: row.name || '纹章团长',
    avatar: row.avatar || '',
    cleared: row.cleared || 0,
    stars: row.stars || 0,
    power: row.power || 0,
    hero: row.hero || 0,
    lordLv: row.lordLv || 1,
    equipSum: row.equipSum || 0,
    lineup: Array.isArray(row.lineup) ? row.lineup : [],
    lineupLv: Array.isArray(row.lineupLv) ? row.lineupLv : [],
    likes: row.likes || 0,
    me: row.userId === userId,
  }));

  const myIdx = list.findIndex((x) => x.me);
  const countRes = await col.count();
  return {
    board,
    top: list,
    rank: myIdx >= 0 ? myIdx + 1 : 0,
    total: (countRes && countRes.total) || list.length,
  };
}

async function handleRankLike(req) {
  const { platform } = requireUser(req);
  const body = req.body || {};
  const targetId = String(body.targetId || '').trim();
  if (!targetId) throw httpError(400, 'BAD_REQUEST', 'missing targetId');

  const db = getDb();
  const _ = db.command;
  const col = collection('rank', platform);
  const res = await col.where({ userId: targetId }).limit(1).get();
  const doc = res && Array.isArray(res.data) && res.data[0];
  if (!doc) return { liked: false, likes: 0 };

  await col.doc(doc._id).update({ likes: _.inc(1) });
  return { liked: true, likes: (doc.likes || 0) + 1 };
}

module.exports = {
  handleRankSubmit,
  handleRankList,
  handleRankLike,
};
