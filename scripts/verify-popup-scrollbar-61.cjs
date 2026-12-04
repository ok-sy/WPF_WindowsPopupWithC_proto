// POL-02-01 : 창 구조
// POL-16-02 : 재현 가능한 검증
// ■ 팝업 공통 스크롤바(TODO61-23 후속, 2026-12-04)를 headless Edge에서 실측한다. 저장소 루트에서: node scripts/verify-popup-scrollbar-61.cjs
// - 일반 스크롤바(오버레이 끔)·100% 배율. 폐쇄망 전역 CSS 재현본을 넣은 경우와 뺀 경우 모두 팝업 루트 규칙으로 같은 모양인지 본다.
// - 확인: 폭 15, Thumb 채색 #C4C4C4 폭 7(사방 4 투명), 화살표 없음(트랙 맨 위부터 Thumb), Thumb 길이 = max(17, 트랙 × 보이는 높이 / 전체 높이),
//   스크롤 영역이 본문 오른쪽 끝·머리글 아래·푸터 위까지 닿고 글자는 28·24 안쪽에서 시작(WPF CheckPopupScrollBar61_23과 같은 관계).
// - 결과: .offline-verify/popup-scrollbar-61/<scenario>.png, measures.json
const fs = require('fs'), path = require('path'), http = require('http'), {spawn} = require('child_process');
const root = path.resolve(__dirname, '..'), output = path.join(root, '.offline-verify/popup-scrollbar-61');
const compiled = require('../zero-rule-web/node_modules/next/dist/compiled/webpack/webpack');
const WebSocket = require('../zero-rule-web/node_modules/next/dist/compiled/ws');
compiled.init(); fs.mkdirSync(output, {recursive: true});
fs.writeFileSync(path.join(output, 'urls-shim.js'), 'exports.routerUrlOf = (url) => url;');
let browser, socket, server, checks = 0;
const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
const check = (ok, message) => { if (!ok) throw Error(message); checks++; };
(async () => {
  await new Promise((resolve, reject) => compiled.webpack({mode: 'development', devtool: false,
    entry: path.join(__dirname, 'verify-popup-scrollbar-61-entry.tsx'), output: {path: output, filename: 'bundle.js'},
    resolve: {extensions: ['.tsx', '.ts', '.js'], modules: [path.join(root, 'zero-rule-web/node_modules'), 'node_modules'],
      alias: {'@/lib/urls$': path.join(output, 'urls-shim.js')}},
    module: {rules: [{test: /\.tsx?$/, use: path.join(__dirname, 'verify-ts-loader.cjs'), exclude: /node_modules/}]},
  }, (error, stats) => error || stats.hasErrors() ? reject(error || Error(stats.toString({all: false, errors: true}))) : resolve()));
  server = http.createServer((req, res) => {if (req.url !== '/' && req.url !== '/bundle.js') {res.statusCode = 404; res.end(); return;}
    res.setHeader('Content-Type', req.url === '/bundle.js' ? 'application/javascript' : 'text/html; charset=utf-8');
    res.end(req.url === '/bundle.js' ? fs.readFileSync(path.join(output, 'bundle.js')) : '<!doctype html><body style="margin:0;background:#fff"><div id="root"></div><script src="/bundle.js"></script>');});
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  fs.rmSync(path.join(output, 'edge-profile'), {recursive: true, force: true});
  // 오버레이 스크롤바(Edge Fluent 포함)를 꺼서 실제 Windows 데스크톱 브라우저처럼 스크롤바가 자리를 차지하게 한다.
  browser = spawn('C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', ['--headless=new', '--disable-gpu', '--no-first-run',
    '--disable-features=OverlayScrollbar,msOverlayScrollbarWinStyle,FluentOverlayScrollbar,FluentScrollbar',
    '--remote-debugging-port=9371', '--user-data-dir=' + path.join(output, 'edge-profile'), 'about:blank'], {windowsHide: true, stdio: 'ignore'});
  let targets;
  for (let i = 0; i < 100; i++) {try {targets = await (await fetch('http://127.0.0.1:9371/json/list')).json(); if (targets.length) break;} catch {} await pause(100);}
  socket = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl); await new Promise(resolve => socket.once('open', resolve));
  let id = 0; const waiting = new Map();
  socket.on('message', raw => {const m = JSON.parse(raw); if (waiting.has(m.id)) {const p = waiting.get(m.id); waiting.delete(m.id); m.error ? p.reject(Error(JSON.stringify(m.error))) : p.resolve(m.result);}});
  const send = (method, params = {}) => new Promise((resolve, reject) => {const key = ++id;
    const timer = setTimeout(() => {waiting.delete(key); reject(Error('CDP timeout: ' + method));}, 30000);
    waiting.set(key, {resolve: v => {clearTimeout(timer); resolve(v);}, reject: e => {clearTimeout(timer); reject(e);}}); socket.send(JSON.stringify({id: key, method, params}));});
  const run = async expression => {const result = await send('Runtime.evaluate', {expression, returnByValue: true, awaitPromise: true}); if (result.exceptionDetails) throw Error(JSON.stringify(result.exceptionDetails)); return result.result.value;};
  await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', {width: 900, height: 700, deviceScaleFactor: 1, mobile: false});
  await send('Emulation.setScrollbarsHidden', {hidden: false});
  await send('Page.navigate', {url: 'http://127.0.0.1:' + server.address().port});
  for (let i = 0; i < 100 && !(await run('typeof window.scenario === "function"')); i++) await pause(100);
  const measures = {};
  for (const globalStyle of [false, true])
  for (const name of ['text', 'textVeryLong', 'survey', 'image']) {
    const label = `${name}${globalStyle ? '+global' : ''}`;
    await run(`window.scenario(${JSON.stringify(name)}, ${globalStyle})`); await pause(500);
    const m = await run(`(()=>{
      const frame=document.querySelector('[data-testid=frame]'), paper=frame.querySelector('.MuiPaper-root');
      const scrollers=Array.from(paper.querySelectorAll('*')).filter(e=>['auto','scroll'].includes(getComputedStyle(e).overflowY)&&e.scrollHeight>e.clientHeight+1);
      const s=scrollers[0], r=s.getBoundingClientRect(), p=paper.getBoundingClientRect(), first=s.firstElementChild.getBoundingClientRect();
      const header=paper.firstElementChild.getBoundingClientRect(), footer=paper.lastElementChild.getBoundingClientRect();
      const cs=getComputedStyle(s);
      return {bar:s.offsetWidth-s.clientWidth-parseFloat(cs.borderLeftWidth)-parseFloat(cs.borderRightWidth), right:r.right-parseFloat(cs.borderRightWidth), left:r.left, top:r.top+parseFloat(cs.borderTopWidth),
        bottom:r.bottom-parseFloat(cs.borderBottomWidth), clientHeight:s.clientHeight, scrollHeight:s.scrollHeight, paddingLeft:cs.paddingLeft, paddingTop:cs.paddingTop,
        firstLeft:first.left, firstTop:first.top, firstWidth:first.width, clientWidth:s.clientWidth, paperRight:p.right, headerBottom:header.bottom, footerTop:footer.top, count:scrollers.length};
    })()`);
    const shot = await send('Page.captureScreenshot', {format: 'png'});
    const file = path.join(output, label + '.png'); fs.writeFileSync(file, Buffer.from(shot.data, 'base64'));
    // 스크롤바 열 픽셀: 채색 폭·색과 Thumb 위·아래 끝. 캡처 PNG를 페이지 canvas로 읽는다(별도 PNG 모듈 없음).
    const paint = await run(`(async()=>{
      const img=new Image(); img.src='data:image/png;base64,${shot.data}'; await img.decode();
      const c=document.createElement('canvas'); c.width=img.width; c.height=img.height; const g=c.getContext('2d'); g.drawImage(img,0,0);
      const px=(x,y)=>Array.from(g.getImageData(x,y,1,1).data).slice(0,3);
      const isThumb=([r,gg,b])=>Math.abs(r-196)<=2&&Math.abs(gg-196)<=2&&Math.abs(b-196)<=2;
      const x0=Math.round(${m.right}-15), y0=Math.round(${m.top}), y1=Math.round(${m.bottom});
      const rows=[]; for(let y=y0;y<y1;y++) if(isThumb(px(x0+7,y))) rows.push(y);
      const mid=rows.length?rows[Math.floor(rows.length/2)]:y0;
      const cols=[]; for(let x=x0;x<x0+15;x++) if(isThumb(px(x,mid))) cols.push(x-x0);
      return {first:rows[0]-y0,last:rows[rows.length-1]-y0,rows:rows.length,cols};
    })()`);
    measures[label] = {...m, paint};
    const expectedThumb = Math.max(17, m.clientHeight * m.clientHeight / m.scrollHeight);
    check(m.bar === 15, `${label}: scrollbar width 15 (${m.bar})`);
    {
      check(JSON.stringify(paint.cols) === JSON.stringify([4, 5, 6, 7, 8, 9, 10]), `${label}: thumb paint is 7 wide at 4..10 (${paint.cols})`);
      // 끝은 반원이라 맨 위 줄은 가운데만 칠해진다(가운데 열 기준 첫 줄 = 트랙 위 4). 화살표가 있으면 Thumb가 그만큼 아래에서 시작한다.
      check(paint.first >= 4 && paint.first <= 5, `${label}: thumb starts 4 below the track top (no arrow) (${paint.first})`);
      check(Math.abs(paint.rows + 8 - expectedThumb) <= 1.5, `${label}: thumb length ${paint.rows + 8} = max(17, ${expectedThumb.toFixed(1)})`);
    }
    if (name !== 'image') {
      // 본문 스크롤 상자: 본문 오른쪽 끝·머리글 아래·푸터 위, 글자는 28·24 안쪽(여백이 스크롤 안쪽).
      check(Math.abs(m.right - m.paperRight) < 0.6 && Math.abs(m.top - m.headerBottom) < 0.6 && Math.abs(m.bottom - m.footerTop) < 0.6,
        `${label}: scroll area spans the body edge (right ${m.right}/${m.paperRight}, top ${m.top}/${m.headerBottom}, bottom ${m.bottom}/${m.footerTop})`);
      check(m.paddingLeft === '28px' && m.paddingTop === '24px' && Math.abs(m.firstLeft - (m.left + 28)) < 0.6 && Math.abs(m.firstTop - (m.top + 24)) < 0.6,
        `${label}: content starts 28/24 inside the scroll area`);
    } else {
      check(m.paddingLeft === '16px' && Math.abs(m.firstLeft - (m.left + 1 + 16)) < 0.6, `${label}: image description text is inside padding 16 and the bar is at the box edge`);
    }
  }
  fs.writeFileSync(path.join(output, 'measures.json'), JSON.stringify(measures, null, 2));
  console.log(`PASS: ${checks} popup scrollbar checks · ${path.relative(root, output)}`);
})().catch(error => { console.error(error); process.exitCode = 1; }).finally(() => { socket?.close(); browser?.kill(); server?.close(); });
