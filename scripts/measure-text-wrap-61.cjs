// POL-16-02 : 재현 가능한 검증
// ■ 본문 줄바꿈·줄 높이 웹·WPF 측정(2026-11-30, TODO61-23 글꼴 렌더링 차이)
// 저장소 루트에서 웹 의존성 설치 후 실행: node scripts/measure-text-wrap-61.cjs
// - 같은 데이터를 관리자 미리보기(PopupPreview, headless Edge)와 WPF PopupWindow(PopupParityCapture --lines)에 그려
//   본문 문단마다 줄 수·줄바꿈 위치·줄 간격·문단 높이를 Windows 배율(100·125·150·175%)별로 비교한다.
// - 웹은 deviceScaleFactor, WPF는 SetRootDpi로 배율을 준다. 레이아웃 단위는 둘 다 DIP(CSS px).
// - 결과: .offline-verify/text-wrap/report.md·report.json. 판정 없이 측정만 한다(차이가 큰 곳을 고르기 위한 도구).
const fs = require('fs'), path = require('path'), http = require('http'), {spawn, execFileSync} = require('child_process');
const root = path.resolve(__dirname, '..'), output = path.join(root, '.offline-verify/text-wrap');
const compiled = require('../zero-rule-web/node_modules/next/dist/compiled/webpack/webpack');
const WebSocket = require('../zero-rule-web/node_modules/next/dist/compiled/ws');
compiled.init(); fs.mkdirSync(output, {recursive: true});
fs.writeFileSync(path.join(output, 'urls-shim.js'), 'exports.routerUrlOf = (url) => url;');
const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
const SCALES = (process.env.WRAP_SCALES || '1,1.25,1.5,1.75').split(',').map(Number);
let browser, socket, server;

/* 측정 데이터. 한글 공지 문장에 영문·숫자·괄호·주소·긴 단어를 섞어 줄바꿈 규칙 차이가 드러나게 한다. */
const NOTICE = '[안내] 2026년 12월 정기 보안 점검이 진행됩니다. 점검 시간(12/15 22:00~24:00)에는 사내 포털과 메일(mail.example.co.kr) 접속이 일시 중단될 수 있으니 업무에 참고하시기 바랍니다. 문의: 정보보안팀 내선 1234, Security-Operations-Center@example.co.kr';
const SHORT = '점검 시간에는 사내 포털과 메일 접속이 일시 중단될 수 있으니 업무에 참고하시기 바랍니다. VPN·Outlook·Teams 포함.';
const base = {displayMode: 'SINGLE', displayOrder: 1, sizeMode: 'FIXED', widthRatio: 0.7, heightRatio: 0.75, minimumWidth: 300, minimumHeight: 300,
  maximumWidth: 1200, maximumHeight: 900, showHeader: true, showFooter: true, showCloseButton: true, showDoNotShowAgain: false, showLater: false, questions: []};
const para = (text, run = {}, alignment = 'LEFT') => ({alignment, runs: [{text, ...run}]});
const option = (optionId, text) => ({optionId, value: String(optionId), text, sortOrder: optionId, isCorrect: false});
const fixtures = [];
for (const width of [360, 560, 720, 1000]) {
  fixtures.push({...base, popupId: `PLAIN-${width}`, popupType: 'TEXT', title: '일반 본문', width, height: 900, content: {showPlainText: true, plainText: NOTICE}});
  fixtures.push({...base, popupId: `RICH-${width}`, popupType: 'TEXT', title: '서식 본문 기본', width, height: 900,
    content: {showPlainText: true, plainText: NOTICE, textBlocks: [para(NOTICE)]}});
}
for (const width of [560, 720]) {
  fixtures.push({...base, popupId: `FONTS-${width}`, popupType: 'TEXT', title: '서식 글꼴', width, height: 900, content: {showPlainText: true, plainText: SHORT,
    textBlocks: [para(SHORT, {size: 16}), ...['Malgun Gothic', 'Gulim', 'Dotum', 'Batang', 'Noto Sans KR'].map(font => para(SHORT, {size: 16, font}))]}});
  fixtures.push({...base, popupId: `SIZES-${width}`, popupType: 'TEXT', title: '서식 크기', width, height: 900, content: {showPlainText: true, plainText: SHORT,
    textBlocks: [para(SHORT, {size: 12}), para(SHORT, {size: 20}), para(SHORT, {size: 16, bold: true}), para(SHORT, {size: 32}),
      {alignment: 'CENTER', runs: [{text: '가운데 정렬 섞인 크기 ', size: 14}, {text: SHORT, size: 24, bold: true}]}]}});
  fixtures.push({...base, popupId: `SURVEY-${width}`, popupType: 'SURVEY', title: '설문 선택지', width, height: 900,
    content: {surveyTitle: '교육 만족도 조사', description: SHORT}, questions: [
      {questionId: 1, title: NOTICE, questionType: 'SINGLE_CHOICE', optionLayout: 'VERTICAL', isRequired: true, isScored: false, sortOrder: 1,
        options: [option(1, '매우 그렇다'), option(2, SHORT), option(3, NOTICE)]}]});
}
const toWpf = p => ({...p, deliveryId: 'D-' + p.popupId, showFooterButton: p.showCloseButton,
  footerAction: p.popupType === 'SURVEY' ? 'SUBMIT' : 'CLOSE', useBackgroundOverlay: false, popupPosition: 'CENTER'});
const norm = s => s.replace(/\s+/g, '');

(async () => {
  await new Promise((resolve, reject) => compiled.webpack({mode: 'development', devtool: false,
    entry: path.join(__dirname, 'verify-popup-parity-entry.tsx'), output: {path: output, filename: 'bundle.js'},
    resolve: {extensions: ['.tsx', '.ts', '.js'], modules: [path.join(root, 'zero-rule-web/node_modules'), 'node_modules'],
      alias: {'@/features/PopupcommonComponent$': path.join(root, 'zero-rule-web/main/src/features/PopupcommonComponent/index.ts'), '@/lib/urls$': path.join(output, 'urls-shim.js')}},
    module: {rules: [{test: /\.tsx?$/, use: path.join(__dirname, 'verify-ts-loader.cjs'), exclude: /node_modules/},
      {test: /\.css$/, use: path.join(__dirname, 'verify-css-loader.cjs')}]},
  }, (error, stats) => error || stats.hasErrors() ? reject(error || Error(stats.toString({all: false, errors: true}))) : resolve()));

  // 1. WPF 먼저: 문단 글자 목록을 얻어 웹에서 같은 글자의 요소를 찾는다.
  const wpfJson = path.join(output, 'wpf-popups.json');
  fs.writeFileSync(wpfJson, JSON.stringify(fixtures.map(toWpf), null, 2));
  execFileSync('dotnet', ['run', '--project', path.join(__dirname, 'PopupParityCapture'), '-v', 'q', '--', '--lines', wpfJson, output, SCALES.join(',')], {stdio: 'inherit'});
  const wpf = {};
  for (const p of fixtures) for (const s of SCALES) wpf[p.popupId + '@' + s] = JSON.parse(fs.readFileSync(path.join(output, `${p.popupId}.lines.${s}.json`), 'utf8'));

  const logo = path.join(root, 'zero-rule-web/main/public/images/popup-header-logo.png');
  server = http.createServer((req, res) => {
    const file = req.url === '/images/popup-header-logo.png' ? logo : /^\/[\w.-]+\.js$/.test(req.url) ? path.join(output, req.url.slice(1)) : null;
    if (file && fs.existsSync(file)) { res.setHeader('Content-Type', file.endsWith('.js') ? 'application/javascript' : 'image/png'); res.end(fs.readFileSync(file)); return; }
    res.setHeader('Content-Type', 'text/html; charset=utf-8'); res.end('<!doctype html><body style="margin:0;background:#fff"><div id="root"></div><script src="/bundle.js"></script>');
  });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  const profile = path.join(output, 'edge-profile'); fs.rmSync(profile, {recursive: true, force: true});
  browser = spawn('C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', ['--headless=new', '--disable-gpu', '--no-first-run',
    '--remote-debugging-port=9367', '--user-data-dir=' + profile, 'about:blank'], {windowsHide: true, stdio: 'ignore'});
  let targets;
  for (let i = 0; i < 100; i++) {try {targets = await (await fetch('http://127.0.0.1:9367/json/list')).json(); if (targets.length) break;} catch {} await pause(100);}
  socket = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl); await new Promise(resolve => socket.once('open', resolve));
  let id = 0; const waiting = new Map();
  socket.on('message', raw => {const m = JSON.parse(raw); if (waiting.has(m.id)) {const p = waiting.get(m.id); waiting.delete(m.id); m.error ? p.reject(Error(JSON.stringify(m.error))) : p.resolve(m.result);}});
  const send = (method, params = {}) => new Promise((resolve, reject) => {const key = ++id; waiting.set(key, {resolve, reject}); socket.send(JSON.stringify({id: key, method, params}));});
  const run = async expression => {const result = await send('Runtime.evaluate', {expression, returnByValue: true, awaitPromise: true}); if (result.exceptionDetails) throw Error(JSON.stringify(result.exceptionDetails)); return result.result.value;};
  await send('Runtime.enable'); await send('Page.enable');
  await send('Page.navigate', {url: 'http://127.0.0.1:' + server.address().port});
  for (let i = 0; i < 100; i++) {if (await run('typeof window.mountParity === "function"')) break; await pause(100);}
  // 웹 줄 측정: 글자마다 Range 상자를 재어 지금 줄 상자와 세로로 겹치지 않으면 새 줄('\n'은 강제 줄바꿈). 흰 판 기준 CSS px.
  await run(`window.measureLines = (targets) => {
    const panel = document.querySelector('#frame .MuiPaper-root'), f = panel.getBoundingClientRect();
    const norm = s => s.replace(/\\s+/g, '');
    const els = Array.from(panel.querySelectorAll('*'));
    const seen = {};
    return targets.map(target => {
      // 같은 글자 문단이 여럿이면 나온 순서대로 대응시킨다(WPF 문단 순서 = 화면 순서).
      // 줄 상자 높이를 비교해야 하므로 글자 span(inline)이 아니라 문단 블록 요소를 고른다.
      const block = e => getComputedStyle(e).display !== 'inline';
      const same = els.filter(e => block(e) && norm(e.textContent) === target && e.getBoundingClientRect().width > 0)
        .filter(e => !Array.from(e.children).some(c => block(c) && norm(c.textContent) === target));
      const el = same[seen[target] = (seen[target] ?? -1) + 1] || null;
      if (!el) return null;
      const lines = []; let cur = '', top = null, bottom = null;
      const flush = () => { if (top != null) lines.push({text: cur, top: +(top - f.y).toFixed(2), bottom: +(bottom - f.y).toFixed(2)}); cur = ''; top = null; bottom = null; };
      const walker = document.createTreeWalker(el, NodeFilter.SHOW_TEXT); let node;
      const range = document.createRange();
      while ((node = walker.nextNode())) {
        for (let i = 0; i < node.data.length; i++) {
          const ch = node.data[i];
          if (ch === '\\n') { flush(); continue; }
          range.setStart(node, i); range.setEnd(node, i + 1);
          const r = Array.from(range.getClientRects()).find(x => x.width > 0 || x.height > 0);
          if (r) { if (top != null && r.top >= bottom - 0.5) flush(); top = top == null ? r.top : Math.min(top, r.top); bottom = bottom == null ? r.bottom : Math.max(bottom, r.bottom); }
          cur += ch;
        }
      }
      flush();
      const b = el.getBoundingClientRect();
      return {text: el.textContent, top: +(b.top - f.y).toFixed(2), height: +b.height.toFixed(2), width: +b.width.toFixed(2), lines};
    });
  }`);

  // 2. 배율별 웹 측정과 대조
  const rows = [], detail = [];
  for (const s of SCALES) {
    await send('Emulation.setDeviceMetricsOverride', {width: 1400, height: 1000, deviceScaleFactor: s, mobile: false}); await pause(200);
    for (const p of fixtures) {
      await run(`window.mountParity(${JSON.stringify(p)})`); await pause(500);
      const w = wpf[p.popupId + '@' + s];
      const targets = w.blocks.map(b => norm(b.text));
      const web = await run(`window.measureLines(${JSON.stringify(targets)})`);
      w.blocks.forEach((b, i) => {
        const v = web[i];
        const lens = ls => ls.map(l => norm(l.text).length);
        const wpfLens = lens(b.lines), webLens = v ? lens(v.lines) : null;
        let firstDiff = -1;
        if (webLens) for (let k = 0; k < Math.max(wpfLens.length, webLens.length); k++) if (wpfLens[k] !== webLens[k]) { firstDiff = k; break; }
        const pitch = ls => ls.length > 1 ? (ls[ls.length - 1].top - ls[0].top) / (ls.length - 1) : null;
        const row = {popup: p.popupId, scale: s, block: i, sample: b.text.trim().slice(0, 18), wpfLines: b.lines.length, webLines: v ? v.lines.length : null,
          firstDiffLine: firstDiff, wpfHeight: b.height, webHeight: v ? v.height : null, heightDiff: v ? +(v.height - b.height).toFixed(2) : null,
          wpfPitch: pitch(b.lines), webPitch: v ? pitch(v.lines) : null, topDiff: v ? +(v.top - b.top).toFixed(2) : null};
        rows.push(row);
        detail.push({...row, wpfBreaks: b.lines.map(l => l.text), webBreaks: v ? v.lines.map(l => l.text) : null});
      });
    }
  }
  fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(detail, null, 2));
  const fmt = n => n == null ? '-' : typeof n === 'number' ? (Math.round(n * 100) / 100).toString() : n;
  const md = ['# 본문 줄바꿈·줄 높이 웹·WPF 측정', '', `배율: ${SCALES.map(s => s * 100 + '%').join(' · ')} · 단위 DIP(CSS px) · 흰 판 기준`, '',
    '| 팝업 | 배율 | 문단 | 글자 | 줄 수 WPF/웹 | 첫 차이 줄 | 높이 WPF/웹(차) | 줄 간격 WPF/웹 | 위치 차 |', '|---|---|---|---|---|---|---|---|---|',
    ...rows.map(r => `| ${r.popup} | ${r.scale * 100}% | ${r.block} | ${r.sample} | ${r.wpfLines}/${fmt(r.webLines)} | ${r.firstDiffLine < 0 ? '같음' : r.firstDiffLine + 1} | ${fmt(r.wpfHeight)}/${fmt(r.webHeight)} (${fmt(r.heightDiff)}) | ${fmt(r.wpfPitch)}/${fmt(r.webPitch)} | ${fmt(r.topDiff)} |`)];
  fs.writeFileSync(path.join(output, 'report.md'), md.join('\n'));
  const summary = {blocks: rows.length, missing: rows.filter(r => r.webLines == null).length, lineCountDiff: rows.filter(r => r.webLines != null && r.webLines !== r.wpfLines).length,
    breakDiff: rows.filter(r => r.firstDiffLine >= 0).length, heightOver2: rows.filter(r => Math.abs(r.heightDiff ?? 0) > 2).length};
  console.log('MEASURED: ' + JSON.stringify(summary) + ' · ' + output);
})().catch(error => { console.error(error); process.exitCode = 1; }).finally(() => { try { socket && socket.close(); } catch {} try { browser && browser.kill(); } catch {} try { server && server.close(); } catch {} });
