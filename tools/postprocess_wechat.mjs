#!/usr/bin/env node
/**
 * 微信小游戏导出后置修复脚本 (tools/postprocess_wechat.mjs)
 *
 * 解决导出的 wechat-minigame/minigame 在微信开发者工具及真机上的常见问题：
 * 1. 关闭 project.config.json 与 project.private.config.json 的 ignoreDevUnusedFiles（过滤无依赖文件），
 *    防止 wasmcode/*.wasm.br 因未被 JS 静态 require 而被开发者工具打包器过滤为空文件（导致 read plugin file empty）。
 * 2. 清理 game.json 中未使用的空分包 data-package（当前资源包走 CloudBase CDN 加载），并删除空的 data-package 目录。
 * 3. 为 wasmcode/game.js 写入非空合法入口，并将 wasmcode/*.wasm.br 等文件权限统一修复为 0644（导出器默认 0600）。
 * 4. 在宿主域（unity-namespace.js + webgl.wasm.framework.unityweb.js）注入 __hostInstantiateWasm，
 *    先确保 wx.loadSubpackage('wasmcode') 完成，再用宿主域 WXWebAssembly.instantiate 加载 /wasmcode/*.wasm.br，
 *    彻底规避 UnityPlugin isolatedContext 插件隔离域读取宿主分包时报 Error: read plugin file empty 及特性开关超时问题。
 * 5. 同步替换封面图 images/background.jpg。
 */

import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PROJECT_ROOT = path.resolve(__dirname, '..');
const MINIGAME_DIR = path.join(PROJECT_ROOT, 'wechat-minigame', 'minigame');

if (!fs.existsSync(MINIGAME_DIR)) {
    console.error(`[postprocess_wechat] 未找到导出目录: ${MINIGAME_DIR}`);
    process.exit(1);
}

// 1. 清理 game.json 中的空 data-package 分包，并移除 minigame/data-package 目录
function fixGameJson() {
    const gameJsonPath = path.join(MINIGAME_DIR, 'game.json');
    if (!fs.existsSync(gameJsonPath)) return;

    const raw = fs.readFileSync(gameJsonPath, 'utf8').trim();
    const data = JSON.parse(raw);

    if (Array.isArray(data.subpackages)) {
        data.subpackages = data.subpackages.filter((item) => item && item.name !== 'data-package');
    }
    if (Array.isArray(data.parallelPreloadSubpackages)) {
        data.parallelPreloadSubpackages = data.parallelPreloadSubpackages.filter(
            (item) => item && item.name !== 'data-package',
        );
    }

    fs.writeFileSync(gameJsonPath, `${JSON.stringify(data, null, 2)}\n`, 'utf8');

    const emptyDataPkgDir = path.join(MINIGAME_DIR, 'data-package');
    if (fs.existsSync(emptyDataPkgDir)) {
        fs.rmSync(emptyDataPkgDir, { recursive: true, force: true });
    }
    console.log('[postprocess_wechat] 已清理 game.json 与空 data-package 分包');
}

// 2. 修复 wasmcode 分包入口与全部导出文件权限 (0600 -> 0644)
function fixWasmSubpackageAndPermissions() {
    const wasmDir = path.join(MINIGAME_DIR, 'wasmcode');
    if (!fs.existsSync(wasmDir)) {
        throw new Error(`缺少 wasmcode 目录: ${wasmDir}`);
    }

    const wasmFiles = fs.readdirSync(wasmDir).filter((f) => f.endsWith('.wasm.br') || f.endsWith('.wasm'));
    if (wasmFiles.length === 0) {
        throw new Error(`wasmcode 目录下未找到 .wasm.br 文件: ${wasmDir}`);
    }

    const wasmEntryPath = path.join(wasmDir, 'game.js');
    const entryCode = [
        '// wasmcode subpackage entry (keep non-empty so DevTools packs subpackage assets)',
        'if (typeof GameGlobal !== "undefined") {',
        '  GameGlobal.__wujinWasmSubpkgLoaded = true;',
        '}',
        '',
    ].join('\n');
    fs.writeFileSync(wasmEntryPath, entryCode, 'utf8');

    function chmodTree(dir) {
        for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
            const full = path.join(dir, entry.name);
            if (entry.isDirectory()) {
                fs.chmodSync(full, 0o755);
                chmodTree(full);
            } else if (entry.isFile()) {
                fs.chmodSync(full, 0o644);
            }
        }
    }
    chmodTree(MINIGAME_DIR);
    console.log(`[postprocess_wechat] 已校验 wasmcode (${wasmFiles.join(', ')}) 并修复文件权限为 0644`);
}

// 3. 关闭 project.config.json 与 project.private.config.json 的 ignoreDevUnusedFiles
function fixProjectConfigs() {
    const configPath = path.join(MINIGAME_DIR, 'project.config.json');
    if (fs.existsSync(configPath)) {
        const cfg = JSON.parse(fs.readFileSync(configPath, 'utf8'));
        cfg.setting = cfg.setting || {};
        cfg.setting.ignoreDevUnusedFiles = false;
        cfg.setting.ignoreUploadUnusedFiles = false;
        cfg.packOptions = cfg.packOptions || { ignore: [], include: [] };
        cfg.packOptions.include = Array.isArray(cfg.packOptions.include) ? cfg.packOptions.include : [];
        const hasWasmInclude = cfg.packOptions.include.some(
            (item) => item && item.value === 'wasmcode' && item.type === 'folder',
        );
        if (!hasWasmInclude) {
            cfg.packOptions.include.push({ value: 'wasmcode', type: 'folder' });
        }
        fs.writeFileSync(configPath, `${JSON.stringify(cfg, null, 2)}\n`, 'utf8');
    }

    const privateConfigPath = path.join(MINIGAME_DIR, 'project.private.config.json');
    if (fs.existsSync(privateConfigPath)) {
        const priv = JSON.parse(fs.readFileSync(privateConfigPath, 'utf8'));
        priv.setting = priv.setting || {};
        priv.setting.ignoreDevUnusedFiles = false;
        priv.setting.ignoreUploadUnusedFiles = false;
        fs.writeFileSync(privateConfigPath, `${JSON.stringify(priv, null, 2)}\n`, 'utf8');
    }
    console.log('[postprocess_wechat] 已关闭 ignoreDevUnusedFiles / ignoreUploadUnusedFiles');
}

// 4. 注入宿主域 WXWebAssembly.instantiate 钩子，彻底绕开插件隔离域 read plugin file empty
function injectHostWasmInstantiator() {
    const nsPath = path.join(MINIGAME_DIR, 'unity-namespace.js');
    const fwPath = path.join(MINIGAME_DIR, 'webgl.wasm.framework.unityweb.js');

    const markerStart = '// [WUJIN_HOST_WASM_BOOT_START]';
    const markerEnd = '// [WUJIN_HOST_WASM_BOOT_END]';
    const hookBlock = `${markerStart}
let _wujinWasmSubpkgReady = null;
function _ensureWujinWasmSubpackage() {
    if (_wujinWasmSubpkgReady) return _wujinWasmSubpkgReady;
    if (typeof wx === 'undefined' || typeof wx.loadSubpackage !== 'function') {
        _wujinWasmSubpkgReady = Promise.resolve();
        return _wujinWasmSubpkgReady;
    }
    _wujinWasmSubpkgReady = new Promise((resolve) => {
        wx.loadSubpackage({
            name: 'wasmcode',
            success: () => resolve(),
            fail: (err) => {
                console.warn('[WasmBoot] loadSubpackage(wasmcode) warn:', err);
                resolve();
            },
        });
    });
    return _wujinWasmSubpkgReady;
}
unityNamespace.__hostInstantiateWasm = function (imports, receiveInstance, origInstantiateWasm, mod) {
    const cfg = GameGlobal.managerConfig || {};
    const md5 = cfg.CODE_FILE_MD5 || '';
    const gameName = cfg.GAME_NAME || 'webgl';
    const rawRel = (mod && typeof mod.wasmPath === 'string' && mod.wasmPath)
        ? mod.wasmPath
        : \`wasmcode/\${md5}.\${gameName}.wasm.code.unityweb.wasm.br\`;
    const cleanRel = rawRel.replace(/^\\/+/, '');
    const absPath = \`/\${cleanRel}\`;
    const hostWA = GameGlobal.WXWebAssembly || (typeof WXWebAssembly !== 'undefined' ? WXWebAssembly : null);
    if (!hostWA || typeof hostWA.instantiate !== 'function') {
        if (typeof origInstantiateWasm === 'function') {
            return origInstantiateWasm(imports, receiveInstance);
        }
        return {};
    }
    _ensureWujinWasmSubpackage()
        .then(() => hostWA.instantiate(absPath, imports).catch(() => hostWA.instantiate(cleanRel, imports)))
        .then((res) => {
            const inst = (res && res.instance) ? res.instance : res;
            const wasmMod = res && res.module;
            console.info('[WasmBoot] host WXWebAssembly.instantiate ok:', cleanRel);
            receiveInstance(inst, wasmMod);
        })
        .catch((hostErr) => {
            console.warn('[WasmBoot] host WXWebAssembly.instantiate failed, fallback to plugin:', hostErr);
            if (typeof origInstantiateWasm === 'function') {
                try {
                    origInstantiateWasm(imports, receiveInstance);
                } catch (fallbackErr) {
                    console.error('[WasmBoot] plugin instantiate fallback failed:', fallbackErr);
                }
            }
        });
    return {};
};
GameGlobal.unityNamespace = unityNamespace;
${markerEnd}`;

    let nsCode = fs.readFileSync(nsPath, 'utf8');
    if (nsCode.includes(markerStart) && nsCode.includes(markerEnd)) {
        const sIdx = nsCode.indexOf(markerStart);
        const eIdx = nsCode.indexOf(markerEnd) + markerEnd.length;
        nsCode = `${nsCode.slice(0, sIdx)}${hookBlock}${nsCode.slice(eIdx)}`;
    } else {
        const exportLine = 'export default GameGlobal.unityNamespace;';
        if (nsCode.includes(exportLine)) {
            nsCode = nsCode.replace(exportLine, `${hookBlock}\n${exportLine}`);
        } else {
            nsCode = `${nsCode}\n${hookBlock}\n`;
        }
    }
    fs.writeFileSync(nsPath, nsCode, 'utf8');

    let fwCode = fs.readFileSync(fwPath, 'utf8');
    const fwMarker = '__hostInstantiateWasm';
    const rawSnippet = 'if(Module["instantiateWasm"]){try{return Module["instantiateWasm"](info,receiveInstance)}';
    const patchedSnippet = 'if((GameGlobal&&GameGlobal.unityNamespace&&GameGlobal.unityNamespace.__hostInstantiateWasm)||Module["instantiateWasm"]){try{var __hostIW=GameGlobal&&GameGlobal.unityNamespace&&GameGlobal.unityNamespace.__hostInstantiateWasm;return __hostIW?__hostIW(info,receiveInstance,Module["instantiateWasm"],Module):Module["instantiateWasm"](info,receiveInstance)}';

    if (!fwCode.includes(fwMarker)) {
        if (!fwCode.includes(rawSnippet)) {
            throw new Error('webgl.wasm.framework.unityweb.js 中未找到预期的 Module["instantiateWasm"] 调用点');
        }
        fwCode = fwCode.replace(rawSnippet, patchedSnippet);
        fs.writeFileSync(fwPath, fwCode, 'utf8');
    }

    // 语法静态检查（framework JS 为 CommonJS/IIFE，可直接 node --check）
    execFileSync(process.execPath, ['--check', fwPath], { stdio: 'inherit' });
    console.log('[postprocess_wechat] 已注入宿主域 __hostInstantiateWasm 钩子并通过语法校验');
}

// 5. 同步加载封面图
function syncLoadingCover() {
    const src = path.join(PROJECT_ROOT, 'Assets', 'Resources', 'Art', 'loading.jpg');
    const dst = path.join(MINIGAME_DIR, 'images', 'background.jpg');
    if (fs.existsSync(src) && fs.existsSync(path.dirname(dst))) {
        fs.copyFileSync(src, dst);
        fs.chmodSync(dst, 0o644);
        console.log('[postprocess_wechat] 已同步封面图 images/background.jpg');
    }
}

fixGameJson();
fixWasmSubpackageAndPermissions();
fixProjectConfigs();
injectHostWasmInstantiator();
syncLoadingCover();
console.log('[postprocess_wechat] 微信小游戏包后置处理全部完成！');
