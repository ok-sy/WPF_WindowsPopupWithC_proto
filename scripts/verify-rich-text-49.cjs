// POL-03-02 : 문단·글자 서식
// POL-03-03 : 편집 UI
// ■ 문단·글자 서식과 우클릭 패널을 실제 관리자 편집기 빌드로 확인한다.
// 기본 Windows Edge. 다른 Chromium은 BROWSER_PATH로 지정한다(예: Linux headless Chromium).
// 저장소 루트에서 웹 의존성 설치 후 실행: node scripts/verify-rich-text-49.cjs
const fs = require('fs'), path = require('path'), http = require('http'), {spawn} = require('child_process');
const root = path.resolve(__dirname, '..'), output = path.join(root, '.offline-verify/rich49');
const compiled = require('../zero-rule-web/node_modules/next/dist/compiled/webpack/webpack');
const WebSocket = require('../zero-rule-web/node_modules/next/dist/compiled/ws');
compiled.init(); fs.mkdirSync(output, {recursive: true});
// next/dynamic은 Next 런타임 밖에서 React.lazy로 대신한다.
fs.writeFileSync(path.join(output, 'next-dynamic-shim.js'), `const React = require('react');
module.exports = function dynamic(loader) { const Lazy = React.lazy(() => loader().then((c) => ({ default: c })));
  return (props) => React.createElement(React.Suspense, { fallback: null }, React.createElement(Lazy, props)); };
module.exports.default = module.exports;`);
// 미리보기의 Next 라우터 의존(@/lib/urls)은 경로를 그대로 돌려주는 대역으로 바꾼다.
fs.writeFileSync(path.join(output, 'urls-shim.js'), 'exports.routerUrlOf = (url) => url;');
let browser, socket, server, checks = 0;
const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
const check = (ok, message) => { if (!ok) throw Error(message); checks++; };
(async () => {
  await new Promise((resolve, reject) => compiled.webpack({mode: 'development', devtool: false,
    entry: path.join(__dirname, 'verify-rich-text-49-entry.tsx'), output: {path: output, filename: 'bundle.js'},
    resolve: {extensions: ['.tsx', '.ts', '.js'], modules: [path.join(root, 'zero-rule-web/node_modules'), 'node_modules'],
      alias: {'next/dynamic$': path.join(output, 'next-dynamic-shim.js'), '@/components/ckeditor$': path.join(root, 'zero-rule-web/main/src/components/ckeditor'), '@/lib/urls$': path.join(output, 'urls-shim.js')}},
    module: {rules: [{test: /\.tsx?$/, use: path.join(__dirname, 'verify-ts-loader.cjs'), exclude: /node_modules/},
      // CKEditor 공통 엔진(ckeditor5)의 CSS를 style 태그로 넣는다.
      {test: /\.css$/, use: path.join(__dirname, 'verify-css-loader.cjs')}]},
  }, (error, stats) => error || stats.hasErrors() ? reject(error || Error(stats.toString({all: false, errors: true}))) : resolve()));
  // 편집기는 동적 import라 bundle.js 외 청크도 내려준다.
  server = http.createServer((req, res) => {const script = /^\/[\w.-]+\.js$/.test(req.url) && fs.existsSync(path.join(output, req.url.slice(1)));
    res.setHeader('Content-Type', script ? 'application/javascript' : 'text/html; charset=utf-8');
    res.end(script ? fs.readFileSync(path.join(output, req.url.slice(1))) : '<!doctype html><div id="root"></div><script src="/bundle.js"></script>');});
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  browser = spawn(process.env.BROWSER_PATH || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', ['--headless=new', '--disable-gpu', '--no-first-run',
    ...(process.getuid?.() === 0 ? ['--no-sandbox'] : []),
    '--remote-debugging-port=9339', '--user-data-dir=' + path.join(output, 'edge-profile'), 'about:blank'], {windowsHide: true, stdio: 'ignore'});
  let browserError; browser.on('error', error => { browserError = error; });
  let targets;
  for (let i = 0; i < 100; i++) {try {targets = await (await fetch('http://127.0.0.1:9339/json/list')).json(); if (targets.length) break;} catch {} await pause(100);}
  if (!targets?.length) throw browserError || Error('Chromium did not start; set BROWSER_PATH to its executable');
  socket = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl); await new Promise(resolve => socket.once('open', resolve));
  let id = 0; const waiting = new Map();
  socket.on('message', raw => {const m = JSON.parse(raw); if (waiting.has(m.id)) {const p = waiting.get(m.id); waiting.delete(m.id); m.error ? p.reject(Error(JSON.stringify(m.error))) : p.resolve(m.result);}});
  const send = (method, params = {}) => new Promise((resolve, reject) => {const key = ++id; waiting.set(key, {resolve, reject}); socket.send(JSON.stringify({id: key, method, params}));});
  const run = async expression => {const result = await send('Runtime.evaluate', {expression, returnByValue: true, awaitPromise: true}); if (result.exceptionDetails) throw Error(JSON.stringify(result.exceptionDetails)); return result.result.value;};
  const mouse = async (type, x, y, button = 'left', modifiers = 0) => send('Input.dispatchMouseEvent', {type, x, y, button, buttons: button === 'right' ? 2 : 1, clickCount: 1, modifiers});
  const clickAt = async (x, y, button = 'left', modifiers = 0) => { await mouse('mousePressed', x, y, button, modifiers); await mouse('mouseReleased', x, y, button, modifiers); await pause(120); };
  const center = async selector => run(`(()=>{const r=document.querySelector(${JSON.stringify(selector)}).getBoundingClientRect();return {x:r.left+r.width/2,y:r.top+r.height/2};})()`);
  const click = async selector => { const c = await center(selector); await clickAt(c.x, c.y); };
  const key = async (keyName, code = keyName, keyCode = 0) => {
    // Enter는 text가 있어야 버튼 활성화(click)까지 이어진다.
    await send('Input.dispatchKeyEvent', keyName === 'Enter' ? {type: 'keyDown', key: keyName, code, windowsVirtualKeyCode: keyCode, text: '\r'}
      : {type: 'rawKeyDown', key: keyName, code, windowsVirtualKeyCode: keyCode});
    await send('Input.dispatchKeyEvent', {type: 'keyUp', key: keyName, code, windowsVirtualKeyCode: keyCode}); await pause(80);
  };
  const panelOpen = () => run(`!!document.querySelector('[role=dialog][aria-label="서식"]')`);
  const data = () => run('window.editor().getData()');
  const blocks = () => run('window.lastChange && window.lastChange.blocks');
  /* 편집기 안 문단 글자 위 좌표에서 우클릭(contextmenu). 그 문단에 선택 범위가 있으면 선택한 글자 위를 누른다
     (CKEditor 49는 브라우저처럼 선택 밖을 우클릭하면 커서를 그 위치로 옮긴다). */
  const rightClickParagraph = async (index, modifiers = 0) => {
    const c = await run(`(()=>{const p=document.querySelectorAll('.ck-editor__editable > p')[${index}];const s=window.getSelection();
      if(s.rangeCount&&!s.isCollapsed&&p.contains(s.anchorNode)){const r=s.getRangeAt(0).getClientRects()[0];return {x:r.left+r.width/2,y:r.top+r.height/2};}
      const r=p.getBoundingClientRect();return {x:r.left+${'Math.min(30, r.width/2)'}+parseFloat(getComputedStyle(p).marginLeft||0)*0,y:r.top+r.height/2};})()`);
    await clickAt(c.x, c.y, 'right', modifiers); await pause(150);
  };
  const waitEditor = async () => { for (let i = 0; i < 100; i++) { if (await run('!!window.editor()')) return; await pause(100); } throw Error('editor not ready: ' + errors.join(' | ') + ' / ' + await run('document.body.innerHTML.slice(0, 600)')); };

  const errors = [];
  socket.on('message', raw => { const m = JSON.parse(raw); if (m.method === 'Runtime.exceptionThrown' && !m.params.exceptionDetails.url?.startsWith('chrome-extension://')) errors.push(m.params.exceptionDetails.exception?.description ?? m.params.exceptionDetails.text); });
  // 오류 수집(Runtime.exceptionThrown)은 Edge 기본 확장 프로그램(chrome-extension://) 콘텐츠 스크립트 오류를 제외한다.
  // CKEditor 49는 문서에 포커스가 있어야 편집 영역을 포커스 상태로 본다(headless 창은 포커스가 없어 선택 영역이 그려지지 않음).
  await send('Runtime.enable'); await send('Page.enable'); await send('Emulation.setFocusEmulationEnabled', {enabled: true}); await send('Emulation.setDeviceMetricsOverride', {width: 1000, height: 900, deviceScaleFactor: 1, mobile: false});
  await send('Page.navigate', {url: 'http://127.0.0.1:' + server.address().port});
  for (let i = 0; i < 100; i++) {if (await run('typeof window.mount === "function"')) break; await pause(100);}

  // ── 1. 변환: 문단 속성 indent ↔ margin-left, plainText 무영향, 계약 밖 값 정리 ──
  check(await run(`(()=>{const b=[{alignment:'LEFT',indent:1,runs:[{text:'하나'}]},{alignment:'CENTER',indent:5,runs:[{text:'다섯',bold:true}]},{alignment:'RIGHT',runs:[]},{alignment:'LEFT',runs:[{text:'일반'}]}];
    const html=blocksToHtml(b);return html.includes('<p style="margin-left:40px;">')&&html.includes('text-align:center;margin-left:200px;')&&JSON.stringify(htmlToBlocks(html))===JSON.stringify(b)
      &&blocksToPlainText(b)==='하나\\n다섯\\n\\n일반';})()`), 'blocks ↔ HTML round trip keeps indent; plainText has no indent spaces');
  check(await run(`[indentFromCss('40px'),indentFromCss('80px'),indentFromCss('60px'),indentFromCss('400px'),indentFromCss('440px'),indentFromCss('2em'),indentFromCss('-40px'),indentFromCss(''),indentFromCss(undefined),indentFromCss('99999999999999999999px')].join()==='1,2,2,10,11,0,0,0,0,0'`),
    '[63] margin-left px maps to level without a level limit (rounded); other units and out-of-range numbers are 0');
  check(await run(`JSON.stringify(readTextBlocks([{alignment:'LEFT',indent:2,runs:[]},{alignment:'LEFT',indent:6,runs:[]},{alignment:'LEFT',indent:11,runs:[]},{alignment:'LEFT',indent:1.5,runs:[]},{alignment:'LEFT',indent:'1',runs:[]},{alignment:'LEFT',indent:0,runs:[]},{alignment:'LEFT',indent:-1,runs:[]},{alignment:'LEFT',indent:Infinity,runs:[]},{alignment:'LEFT',indent:2147483648,runs:[]}]).map(b=>b.indent??0))==='[2,6,11,0,0,0,0,0,0]'`),
    '[63] readTextBlocks keeps levels above 5 and drops non-integer, negative, non-finite and out-of-range values');
  check(await run(`JSON.stringify(htmlToBlocks('<ul><li style="margin-left:40px">목록</li></ul><p style="margin-left:80px; text-indent:20px">문단</p>').map(b=>b.indent??0))==='[0,2]'`),
    'List item margin is not paragraph indent; text-indent is not read');

  // ── 2. 실제 편집기: 기존 데이터 재편집·들여쓰기 명령(단계 수 제한 없음)·내어쓰기·서식 지우기·실행 취소 ──
  await run(`window.mount([{alignment:'LEFT',runs:[{text:'첫 문단 글자',bold:true}]},{alignment:'LEFT',indent:2,runs:[{text:'둘째'}]},{alignment:'CENTER',runs:[{text:'셋째'}]}])`);
  await waitEditor(); await pause(200);
  check((await data()).includes('<p style="margin-left:80px;">둘째</p>'), 'Saved indent reloads into editor as margin-left 80px');
  const toolbarLabels = await run(`Array.from(window.editor().ui.view.toolbar.items).map(i=>i.label||'')`);
  check(toolbarLabels.some(l => /^(Increase indent|들여쓰기 늘리기)$/i.test(l)) && toolbarLabels.some(l => /^(Decrease indent|들여쓰기 줄이기)$/i.test(l)),
    'Toolbar shows indent/outdent buttons: ' + toolbarLabels.join('|'));
  await run('window.select(0, 0)'); await run(`window.editor().execute('indent')`); await pause(100);
  check((await data()).startsWith('<p style="margin-left:40px;">'), 'First indent writes margin-left 40px on the paragraph');
  check(JSON.stringify((await blocks()).map(b => b.indent ?? 0)) === '[1,2,0]' && (await run('window.lastChange.plainText')) === '첫 문단 글자\n둘째\n셋째',
    'Editor change emits paragraph indent and unchanged plainText');
  for (let i = 0; i < 6; i++) await run(`window.editor().execute('indent')`);
  check((await blocks())[0].indent === 7 && (await data()).startsWith('<p style="margin-left:280px;">'), '[63] Repeated indent continues past level 5 (7 = 280px)');
  check(await run(`window.editor().commands.get('indent').isEnabled && window.editor().commands.get('indentBlock').isEnabled && window.editor().commands.get('outdent').isEnabled`),
    '[63] Indent command stays enabled above level 5, outdent stays enabled');
  for (let i = 0; i < 4; i++) await run(`window.editor().execute('indent')`);
  check((await blocks())[0].indent === 11 && (await data()).startsWith('<p style="margin-left:440px;">'), '[63] Level 10 → 11 (440px) keeps 40px steps without clamp');
  await run('window.select(0, 0)'); await run(`window.editor().execute('outdent')`); await pause(50);
  check((await blocks())[0].indent === 10, 'Outdent decreases one level');
  check(!toolbarLabels.some(l => /^(Remove Format|서식 지우기|서식 제거)$/i.test(l)), '[66] Toolbar has no bulk remove-format button');
  check(await run(`(()=>{const sep=Array.from(window.editor().ui.view.toolbar.items).map(i=>i.element.classList.contains('ck-toolbar__separator'));
    return !sep[0]&&!sep[sep.length-1]&&sep.every((v,i)=>!(v&&sep[i+1]));})()`), '[66] Toolbar has no leading/trailing/consecutive separators');
  await run(`window.editor().execute('undo')`); await pause(50);
  check((await blocks())[0].indent === 11, 'Undo restores previous indent');
  await run(`window.editor().setData('<p style="margin-left:300px">붙여넣음</p><p style="margin-left:2em">em</p><p style="margin-left:60px">육십</p><p style="margin-left:99999999999999999999px">과대</p>')`); await pause(100);
  check(JSON.stringify((await blocks()).map(b => b.indent ?? 0)) === '[8,0,2,0]' && (await data()).includes('margin-left:320px'),
    '[63] Loaded/pasted margins are normalized in the model (40px steps, no level limit, non-px and out-of-range removed)');

  // ── 3. 우클릭 펼침 서식 패널 ──
  await run(`window.mount([{alignment:'LEFT',runs:[{text:'가나다라마바사'},{text:'굵은글자',bold:true}]},{alignment:'LEFT',indent:1,runs:[{text:'둘째 문단'}]}])`);
  await waitEditor(); await pause(200);
  await run('window.editor().editing.view.focus()'); await run('window.select(0, 0, 3)');
  await rightClickParagraph(0);
  check(await panelOpen(), 'Right click opens the format panel');
  const layout = await run(`(()=>{const p=document.querySelector('[role=dialog][aria-label="서식"]');const cells=p.querySelectorAll('[data-color-cell]');
    const rows=new Set(Array.from(cells).map(c=>Math.round(c.getBoundingClientRect().top)));
    return {cells:cells.length,rows:rows.size,font:!!p.querySelector('select[aria-label^="글꼴"]'),size:!!p.querySelector('select[aria-label^="크기"]'),
      b:!!p.querySelector('[aria-label^="굵게"]'),i:!!p.querySelector('[aria-label^="기울임"]'),u:!!p.querySelector('[aria-label^="밑줄"]'),
      reset:Array.from(p.querySelectorAll('button')).some(b=>b.textContent.includes('색 초기화')),clear:Array.from(p.querySelectorAll('button')).some(b=>b.textContent.includes('서식 초기화')),
      focus:document.activeElement?.hasAttribute('data-color-cell'),labels:Array.from(cells).every(c=>c.getAttribute('aria-label').startsWith('글자 색 '))};})()`);
  check(layout.cells === 40 && layout.rows === 5 && layout.font && layout.size && layout.b && layout.i && layout.u && !layout.reset && !layout.clear && layout.labels,
    '[66] Panel shows the expanded 8x5 color grid with font, size, B/I/U and no color reset / format clear: ' + JSON.stringify(layout));
  check(layout.focus, 'Opening the panel focuses the color grid');
  check(await run(`['#111827','#6B7280','#DC2626','#EA580C','#CA8A04','#16A34A','#2563EB','#7C3AED'].every(c=>RICH_COLORS.some(x=>x.color===c))`), 'Existing 8 colors stay in the palette');
  // 시연 이슈: 패널 버튼을 누르면 MUI 툴팁이 패널 좌표만큼 어긋나 엉뚱한 곳에 남았다. 네이티브 title만 쓰고 패널 위치는 유지한다.
  const panelRect = () => run(`(()=>{const r=document.querySelector('[role=dialog][aria-label="서식"]').getBoundingClientRect();return r.left+','+r.top;})()`);
  const panelBefore = await panelRect();
  const italicAt = await center('[role=dialog][aria-label="서식"] button[aria-label="기울임"]');
  await mouse('mouseMoved', italicAt.x, italicAt.y); await pause(500);
  await clickAt(italicAt.x, italicAt.y); await pause(300); await clickAt(italicAt.x, italicAt.y); await pause(300);
  check(await run(`document.querySelectorAll('.MuiTooltip-popper').length`) === 0 && await run(`document.querySelector('[role=dialog][aria-label="서식"] button[aria-label="기울임"]').title`) === '기울임',
    'Panel buttons use a native title so no tooltip can jump after a click');
  const indentAt = await center('[role=dialog][aria-label="서식"] span[title="들여쓰기"]');
  check(indentAt.x > 0 && await panelRect() === panelBefore, 'Panel stays in place after clicking a format button');
  await click('[data-color-cell][aria-label="글자 색 빨강"]');
  check(await panelOpen(), 'Panel stays open after applying a color');
  check((await blocks())[0].runs[0].text === '가나다' && (await blocks())[0].runs[0].color === '#DC2626' && (await blocks())[0].runs[1].color === undefined,
    'Color applies only to the selected range');
  check(await run(`window.selectionText()==='가나다'`), 'Selection is preserved after panel interaction');
  check(await run(`document.querySelector('[data-color-cell][aria-label="글자 색 빨강"]').getAttribute('aria-pressed')==='true'`), 'Panel shows current color as selected');
  await click('[aria-label^="굵게"]');
  check((await blocks())[0].runs[0].bold === true && (await blocks())[0].runs[0].color === '#DC2626' && await panelOpen(), 'Bold applies to same selection, panel stays open');
  await run(`(()=>{const s=document.querySelector('select[aria-label^="크기"]');Object.getOwnPropertyDescriptor(HTMLSelectElement.prototype,'value').set.call(s,'24');s.dispatchEvent(new Event('change',{bubbles:true}));})()`); await pause(100);
  await run(`(()=>{const s=document.querySelector('select[aria-label^="글꼴"]');Object.getOwnPropertyDescriptor(HTMLSelectElement.prototype,'value').set.call(s,'Batang');s.dispatchEvent(new Event('change',{bubbles:true}));})()`); await pause(100);
  let first = (await blocks())[0].runs[0];
  check(first.text === '가나다' && first.size === 24 && first.font === 'Batang' && await panelOpen(), 'Size and font selects apply to selection: ' + JSON.stringify(first));
  await click('[aria-label^="기울임"]'); await click('[aria-label^="밑줄"]');
  first = (await blocks())[0].runs[0];
  check(first.italic === true && first.underline === true, 'Italic and underline toggle from the panel');
  // [66] 초기화 버튼 대신 기능별 버튼·기본값 선택으로 되돌린다.
  await click('[aria-label^="굵게"]'); await click('[aria-label^="기울임"]'); await click('[aria-label^="밑줄"]');
  await run(`(()=>{for(const l of ['크기','글꼴']){const s=document.querySelector('select[aria-label^="'+l+'"]');Object.getOwnPropertyDescriptor(HTMLSelectElement.prototype,'value').set.call(s,'');s.dispatchEvent(new Event('change',{bubbles:true}));}})()`); await pause(100);
  check(JSON.stringify((await blocks())[0].runs) === JSON.stringify([{text: '가나다', color: '#DC2626'}, {text: '라마바사'}, {text: '굵은글자', bold: true}]) && await panelOpen(),
    '[66] Individual toggles and default font/size selection revert formats without a clear button: ' + JSON.stringify((await blocks())[0].runs));
  await run(`window.editor().execute('undo')`); await pause(50);
  check((await blocks())[0].runs[0].font === 'Batang', '[66] Undo restores the last individual format change');
  await run(`window.editor().execute('redo')`); await pause(50);
  // 키보드: 방향키 이동·Enter 적용·Esc 닫기 후 편집기 포커스 복귀
  await run(`document.querySelector('[data-color-cell]').focus()`);
  await key('ArrowRight', 'ArrowRight', 39); await key('ArrowDown', 'ArrowDown', 40);
  check(await run(`document.activeElement===document.querySelectorAll('[data-color-cell]')[9]`), 'Arrow keys move inside the color grid');
  await key('Enter', 'Enter', 13);
  check((await blocks())[0].runs[0].color === (await run('RICH_COLORS[9].color')) && await panelOpen(), 'Enter applies the focused color and keeps the panel');
  await key('Escape', 'Escape', 27);
  check(!(await panelOpen()) && await run(`document.activeElement?.classList.contains('ck-editor__editable')`) && await run(`window.selectionText()==='가나다'`),
    'Escape closes the panel and returns focus to the editor selection');
  // 혼합 서식 표시
  await run('window.select(0, 5, 9)'); await rightClickParagraph(0);
  check(await run(`document.querySelector('[aria-label^="굵게"]').getAttribute('aria-pressed')==='mixed' && document.querySelector('[aria-label="굵게 (혼합)"]')!==null`),
    'Mixed bold selection is shown as mixed');
  // 바깥 클릭 닫기
  await click('#outside');
  check(!(await panelOpen()), 'Outside click closes the panel');
  // 커서만 있을 때: 이후 입력 서식으로 적용
  await run('window.editor().editing.view.focus()'); await run('window.select(1, 2)'); await rightClickParagraph(1);
  await click('[data-color-cell][aria-label="글자 색 파랑"]');
  check(await run(`window.editor().model.document.selection.getAttribute('fontColor')==='#2563EB' && window.editor().model.document.selection.isCollapsed`),
    'Collapsed cursor keeps CKEditor meaning (format for next typing)');
  await key('Escape', 'Escape', 27);
  // '서식' 버튼 진입
  await run('window.select(0, 0, 2)');
  await click('button[aria-haspopup="dialog"]');
  check(await panelOpen() && await run(`document.activeElement?.hasAttribute('data-color-cell')`), "'서식' button opens the same panel with keyboard focus");
  await key('Escape', 'Escape', 27);
  // 키보드 진입(Shift+F10 = contextmenu 이벤트, 좌표 0)
  await run(`window.editor().editing.view.focus()`); await run('window.select(0, 0, 2)');
  await run(`document.querySelector('.ck-editor__editable').dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:0,clientX:0,clientY:0}))`); await pause(150);
  check(await panelOpen(), 'Keyboard context menu opens the panel near the caret');
  await key('Escape', 'Escape', 27);
  // Shift+우클릭은 브라우저 기본 메뉴(이벤트를 막지 않음)
  check(await run(`(()=>{const e=new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:2,clientX:50,clientY:50,shiftKey:true});document.querySelector('.ck-editor__editable').dispatchEvent(e);return !e.defaultPrevented;})()`)
    && !(await panelOpen()), 'Shift+right click keeps the browser menu');
  // 화면 가장자리에서도 패널이 화면 안에 있다
  await run(`document.querySelector('.ck-editor__editable').dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:2,clientX:995,clientY:895}))`); await pause(200);
  const edge = await run(`(()=>{const r=document.querySelector('[role=dialog][aria-label="서식"]').getBoundingClientRect();return {l:r.left,t:r.top,r:r.right,b:r.bottom};})()`);
  check(edge.l >= 0 && edge.t >= 0 && edge.r <= 1000 && edge.b <= 900, 'Panel stays inside the viewport at the screen edge: ' + JSON.stringify(edge));
  const shot = await send('Page.captureScreenshot', {format: 'png'}); fs.writeFileSync(path.join(output, 'panel-edge.png'), Buffer.from(shot.data, 'base64'));
  await key('Escape', 'Escape', 27);
  // 읽기 전용: 우클릭·버튼으로 열리지 않음
  await run(`window.mount([{alignment:'LEFT',runs:[{text:'읽기 전용'}]}], true)`); await waitEditor(); await pause(200);
  await run(`document.querySelector('.ck-editor__editable').dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:2,clientX:100,clientY:100}))`); await pause(150);
  check(!(await panelOpen()) && await run(`document.querySelector('button[aria-haspopup="dialog"]').disabled && window.editor().isReadOnly`), 'Read-only editor does not open the panel');

  // ── 4. 미리보기: 문단 전체 왼쪽 여백(줄바꿈 줄 포함) ──
  const long = '가나다라마 '.repeat(30);
  await run(`window.mount([], false, [{alignment:'LEFT',indent:1,runs:[{text:${JSON.stringify(long)}}]},{alignment:'LEFT',runs:[{text:'일반'}]},{alignment:'CENTER',indent:11,runs:[{text:'가운데'}]}])`); await pause(300);
  const preview = await run(`(()=>{const ps=Array.from(document.querySelectorAll('#preview .MuiTypography-root')).filter(e=>e.querySelector('span'));
    const span=ps[0].querySelector('span');const rects=Array.from(span.getClientRects());const base=ps[0].getBoundingClientRect().left, lines=new Map();for(const r of rects){const top=Math.round(r.top);lines.set(top,Math.min(lines.get(top)??Infinity,Math.round(r.left-base)));}return {pad:ps.map(p=>getComputedStyle(p).paddingLeft),lines:lines.size,lefts:[...new Set(lines.values())]};})()`);
  check(preview.pad.join() === '40px,0px,440px' && preview.lines >= 3 && preview.lefts.length === 1 && preview.lefts[0] === 40,
    'Preview indents the whole paragraph including wrapped lines: ' + JSON.stringify(preview));
  // ── 5. POL-03-03 : 편집 UI — 취소선 왕복·문단 메뉴(일괄 서식 초기화 버튼은 없다) ──
  check(await run(`(()=>{const b=htmlToBlocks('<p><s>취소</s><del>삭제</del><strike>구형</strike>일반</p>');
    return b[0].runs.length===2&&b[0].runs[0].text==='취소삭제구형'&&b[0].runs[0].strikethrough===true&&!b[0].runs[1].strikethrough;})()`),
    '[62] s/del/strike become strikethrough and adjacent runs with different styles stay separate');
  check(await run(`(()=>{const b=[{alignment:'RIGHT',indent:1,runs:[{text:'<기존> & 새 값',underline:true,strikethrough:true}]}];
    const restored=htmlToBlocks(blocksToHtml(b));return blocksToHtml(restored)===blocksToHtml(b)
      &&restored[0].runs[0].underline&&restored[0].runs[0].strikethrough&&blocksToPlainText(restored)==='<기존> & 새 값';})()`),
    '[62] combined underline/strikethrough round trip escapes text and preserves paragraph properties/plainText');
  check(await run(`(()=>{const b=readTextBlocks([{runs:[{text:'a',strikethrough:true},{text:'b',strikethrough:false},{text:'c',strikethrough:'true'},{text:'d'}]}]);
    return b[0].runs[0].strikethrough===true&&b[0].runs.slice(1).every(r=>r.strikethrough===undefined);})()`),
    '[62] stored run reader keeps only true boolean and supports older data');

  await run(`window.mount([{alignment:'LEFT',runs:[{text:'가나다라마바사'}]},{alignment:'RIGHT',indent:1,runs:[{text:'둘째 문단'}]}])`);
  await waitEditor(); await pause(200);
  check(await run(`!!window.editor().commands.get('strikethrough')&&Array.from(window.editor().ui.view.toolbar.items).some(i=>/Strikethrough|취소선/i.test(i.label??''))`),
    '[62] existing editor build supports strikethrough and the toolbar exposes it');
  await run('window.editor().editing.view.focus();window.select(0,0,3)');
  await click('button[aria-haspopup="dialog"]');
  check(await run(`(()=>{const p=document.querySelector('[role=dialog][aria-label="서식"]');
    const texts=Array.from(p.querySelectorAll('button')).map(b=>b.textContent);
    return p.querySelector('[aria-label="취소선"]')&&['내어쓰기','들여쓰기','왼쪽 정렬','가운데 정렬','오른쪽 정렬'].every(l=>p.querySelector('[aria-label="'+l+'"]'))
      &&!texts.some(t=>t.includes('초기화'))&&p.querySelectorAll('.MuiDivider-root').length===2;})()`),
    '[62·66] menu contains paragraph controls, no reset buttons and no leftover divider');
  await click('[aria-label="취소선"]');
  check((await blocks())[0].runs[0].strikethrough===true && (await blocks())[0].runs[0].text==='가나다'
    && !(await blocks())[0].runs[1].strikethrough && await run(`window.selectionText()==='가나다'`),
    '[62] strikethrough applies only to selection without losing it');
  await click('[aria-label="밑줄"]');
  check((await blocks())[0].runs[0].underline===true && (await blocks())[0].runs[0].strikethrough===true,
    '[62] panel can combine underline and strikethrough');
  await click('[aria-label="가운데 정렬"]'); await click('[aria-label="들여쓰기"]');
  check((await blocks())[0].alignment==='CENTER' && (await blocks())[0].indent===1
    && (await blocks())[1].alignment==='RIGHT' && await panelOpen(), '[62] paragraph actions affect selected paragraph only and keep panel open');
  await click('[aria-label="취소선"]'); await click('[aria-label="밑줄"]');
  check((await blocks())[0].alignment==='CENTER' && (await blocks())[0].indent===1
    && JSON.stringify((await blocks())[0].runs)===JSON.stringify([{text:'가나다라마바사'}]),
    '[66] individual toggles remove character formatting while keeping alignment and indent');
  await click('[aria-label="내어쓰기"]');
  check(!(await blocks())[0].indent && await run(`document.querySelector('[aria-label="내어쓰기"]').disabled`),
    '[62] outdent reaches zero and becomes disabled: '+JSON.stringify({blocks:await blocks(),disabled:await run(`document.querySelector('[aria-label="내어쓰기"]').disabled`),command:await run(`window.editor().commands.get('outdent').isEnabled`)}));
  for(let i=0;i<6;i++) await click('[aria-label="들여쓰기"]');
  check((await blocks())[0].indent===6 && (await data()).includes('margin-left:240px') && !(await run(`document.querySelector('[aria-label="들여쓰기"]').disabled`))
    && await run(`document.querySelector('[aria-label="문단 서식"]').previousElementSibling.textContent.includes('6단계')&&!document.querySelector('[aria-label="문단 서식"]').previousElementSibling.textContent.includes('/')`),
    '[63] menu indent passes five (6 = 240px), stays enabled and shows the level without a maximum');
  await key('Escape', 'Escape', 27);
  await run(`window.select(0,0,2,1)`); await click('button[aria-haspopup="dialog"]');
  check(await run(`['왼쪽 정렬','가운데 정렬','오른쪽 정렬'].every(l=>document.querySelector('[aria-label="'+l+'"]').getAttribute('aria-pressed')==='mixed')
    &&document.querySelector('[aria-label="문단 서식"]').previousElementSibling.textContent.includes('혼합')`),
    '[62] multi-paragraph mixed alignment and indent are represented as mixed');
  await click('[aria-label="오른쪽 정렬"]'); await click('[aria-label="내어쓰기"]');
  check(JSON.stringify((await blocks()).map(b=>[b.alignment,b.indent??0]))==='[["RIGHT",5],["RIGHT",0]]',
    '[62] paragraph actions apply to every selected paragraph and preserve independent indent levels');
  await key('Escape', 'Escape', 27);
  await run(`window.editor().execute('undo')`); await pause(80);
  check(JSON.stringify((await blocks()).map(b=>b.indent??0))==='[6,1]', '[62] undo restores multi-paragraph indent');
  await run(`window.editor().execute('redo')`); await pause(80);
  check(JSON.stringify((await blocks()).map(b=>b.indent??0))==='[5,0]', '[62] redo reapplies multi-paragraph indent');
  await run(`window.select(1,0)`); await click('button[aria-haspopup="dialog"]'); await click('[aria-label="취소선"]');
  check(await run(`window.editor().model.document.selection.isCollapsed&&window.editor().model.document.selection.getAttribute('strikethrough')===true`),
    '[62] collapsed cursor toggles strikethrough for the next typing');
  await key('Escape', 'Escape', 27);
  await run(`window.editor().model.change(w=>w.insertText('새',{strikethrough:true},window.editor().model.document.selection.getFirstPosition()))`); await pause(80);
  const saved = await blocks();
  await run(`window.mount(${JSON.stringify(saved)}, false, ${JSON.stringify(saved)})`); await waitEditor(); await pause(250);
  check(await run(`htmlToBlocks(window.editor().getData())[1].runs.some(r=>r.text==='새'&&r.strikethrough===true)`),
    '[62] saved strikethrough reloads into the editor');
  const decorated = [{alignment:'RIGHT',indent:1,runs:[{text:'밑줄 취소선',underline:true,strikethrough:true}]}];
  await run(`window.mount([],false,${JSON.stringify(decorated)})`); await waitEditor(); await pause(250);
  // TODO62-5(2026-11-28): 취소선은 안쪽 span(data-rich-strike)에 WPF 글꼴 취소선 위치의 선으로 그린다. 밑줄은 바깥 span의 일반 밑줄.
  check(await run(`['#preview','#rich-blocks-preview'].every(s=>{const e=Array.from(document.querySelectorAll(s+' span[data-rich-strike]')).find(e=>e.textContent==='밑줄 취소선');
    const o=e&&e.parentElement;const cs=e&&getComputedStyle(e);
    return !!e&&getComputedStyle(o).textDecorationLine==='underline'&&cs.textDecorationLine==='underline'&&parseFloat(cs.textUnderlineOffset)<0&&cs.textDecorationSkipInk==='none';})`),
    '[62] TEXT and shared survey/quiz preview display both decorations together');
  // 상단 툴바 숨김(hideToolbar): 호출 조건별 표시·높이·모서리, 켜고 끄기, 숨김 상태의 입력·서식
  const toolbarLayout = () => run(`(()=>{const e=document.querySelector('.ck-editor__editable');
    const tool=document.querySelector('.ck.ck-toolbar').parentElement;const body=tool.nextElementSibling;const p=e.querySelector('p');
    return {toolbar:getComputedStyle(tool).display!=='none'&&tool.getBoundingClientRect().height>0,min:parseFloat(getComputedStyle(e).minHeight),
      bodyTop:getComputedStyle(body).borderTopLeftRadius,bodyBottom:getComputedStyle(body).borderBottomLeftRadius,editTop:getComputedStyle(e).borderTopLeftRadius,
      gapTop:Math.round(body.getBoundingClientRect().top-tool.previousElementSibling.getBoundingClientRect().bottom),pMargin:p?getComputedStyle(p).marginTop:''};})()`);
  const toolbarBlocks = [{alignment:'LEFT',runs:[{text:'툴바 숨김 본문'}]}];
  const shapes = {};
  for (const [name, options, shown, min, top] of [['basic',{},true,140,'0px'],['hideToolbar',{hideToolbar:true},false,140,'4px'],['compact',{compact:true},false,34,'4px'],['compact+hideToolbar',{compact:true,hideToolbar:true},false,34,'4px']]) {
    await run(`window.mount(${JSON.stringify(toolbarBlocks)},false,null,${JSON.stringify(options)})`); await waitEditor(); await pause(250);
    const shape = shapes[name] = await toolbarLayout();
    check(shape.toolbar===shown && shape.min===min && shape.bodyTop===top && shape.bodyBottom==='4px' && shape.editTop===(top==='4px'?'3px':'0px'),
      '[toolbar] '+name+' toolbar, height and corners: '+JSON.stringify(shape));
  }
  check(shapes.hideToolbar.gapTop===0 && shapes.basic.pMargin===shapes.hideToolbar.pMargin,
    '[toolbar] hidden toolbar leaves no blank line and keeps default paragraph spacing: '+JSON.stringify(shapes));
  await run(`window.mount(${JSON.stringify(toolbarBlocks)},false,null,{})`); await waitEditor(); await pause(250);
  await run(`window.keptEditor=window.editor();window.select(0,0,2);window.setEditorOptions({hideToolbar:true})`); await pause(150);
  check(!(await toolbarLayout()).toolbar && await run(`window.editor()===window.keptEditor&&window.selectionText()==='툴바'`), '[toolbar] turning off keeps the editor instance and selection');
  await run(`window.setEditorOptions({})`); await pause(150);
  check((await toolbarLayout()).toolbar && await run(`window.editor()===window.keptEditor&&window.selectionText()==='툴바'&&!!document.querySelector('.ck-reset_all .ck.ck-toolbar')`), '[toolbar] turning on restores the same toolbar');
  check(JSON.stringify(await toolbarLayout())===JSON.stringify(shapes.basic), '[toolbar] turning on again matches the default design');
  await run(`window.mount(${JSON.stringify(toolbarBlocks)},false,null,{hideToolbar:true})`); await waitEditor(); await pause(250);
  await run(`window.editor().editing.view.focus();window.select(0,0,2)`); await run(`window.editor().model.change(w=>w.insertText('입력',window.editor().model.document.selection.getFirstPosition()))`); await pause(80);
  check((await blocks())[0].runs.map(r=>r.text).join('').startsWith('입력'), '[toolbar] hidden toolbar still emits change while typing');
  await run(`window.select(0,0,2)`); await rightClickParagraph(0);
  check(await panelOpen(), '[toolbar] right click opens the format panel while hidden');
  await click('[aria-label="굵게"]');
  check((await blocks())[0].runs[0].bold===true, '[toolbar] right-click format applies and emits change while hidden');
  await key('Escape', 'Escape', 27);
  check(await run(`(()=>{const e=new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:2,clientX:50,clientY:50,shiftKey:true});document.querySelector('.ck-editor__editable').dispatchEvent(e);return !e.defaultPrevented;})()`) && !(await panelOpen()),
    '[toolbar] Shift+right click keeps the browser menu while hidden');
  await run(`window.mount(${JSON.stringify(toolbarBlocks)},true,null,{hideToolbar:true})`); await waitEditor(); await pause(250);
  await run(`document.querySelector('.ck-editor__editable').dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:2,clientX:100,clientY:100}))`); await pause(100);
  check(await run(`window.editor().isReadOnly`) && !(await panelOpen()), '[toolbar] read-only stays locked with no format panel while hidden');
  // 2026-11-18: 위 라벨(hideLabel)·'서식' 버튼(hideFormatButton) 켜고 끄기. 숨겨도 라벨은 묶음 접근 이름, 서식은 우클릭 패널로 지정한다.
  const head = () => run(`(()=>{const ed=document.querySelector('.ck-editor__editable');let root=ed;while(root.parentElement&&!root.parentElement.querySelector(':scope > .MuiStack-root, :scope > .ck-reset_all'))root=root.parentElement;root=root.parentElement;
    const text=Array.from(root.querySelectorAll('.MuiTypography-caption')).map(e=>e.textContent).join('|');const fmt=Array.from(root.querySelectorAll('button')).filter(b=>b.textContent==='서식').length;
    const g=root.getAttribute('role')==='group'?root.getAttribute('aria-label'):null;const row=root.querySelector(':scope > .MuiStack-root');return {label:text.includes('일반 텍스트'),fmt,group:g,row:!!row};})()`);
  for (const [name, options, expected] of [
    ['default', {}, {label: true, fmt: 1, group: null, row: true}],
    ['hideLabel', {hideLabel: true}, {label: false, fmt: 1, group: '일반 텍스트', row: true}],
    ['hideFormatButton', {hideFormatButton: true}, {label: true, fmt: 0, group: null, row: true}],
    ['both', {hideLabel: true, hideFormatButton: true}, {label: false, fmt: 0, group: '일반 텍스트', row: false}],
    ['compact+both', {compact: true, hideLabel: true, hideFormatButton: true}, {label: false, fmt: 0, group: '일반 텍스트', row: false}],
    ['inline+hideFormatButton', {compact: true, inlineLabel: '1', hideFormatButton: true}, {label: false, fmt: 0, group: '일반 텍스트', row: false}],
  ]) {
    await run(`window.mount(${JSON.stringify(toolbarBlocks)},false,null,${JSON.stringify(options)})`); await waitEditor(); await pause(250);
    const h = await head();
    check(JSON.stringify(h) === JSON.stringify(expected), `[2026-11-18] ${name} label/format button visibility: ` + JSON.stringify(h));
  }
  await run(`window.select(0,0,2)`); await pause(100);
  await run(`document.querySelector('.ck-editor__editable').dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:2,clientX:100,clientY:100}))`); await pause(200);
  check(await panelOpen(), '[2026-11-18] With the format button hidden, right click still opens the format panel');
  // 2026-11-17 2번: 편집 영역 기본 글자를 명시한다 — TEXT 본문 15(WPF BodyTextStyle), compact(설명) 14. 지정한 크기(20)는 그대로, 데이터에 size를 넣지 않는다.
  const sizeBlocks = [{alignment:'LEFT',runs:[{text:'기본'},{text:'이십',size:20}]}];
  const editorFont = () => run(`(()=>{const e=window.editor().ui.getEditableElement();const s=Array.from(e.querySelectorAll('span')).find(x=>x.textContent==='이십');return {p:getComputedStyle(e.querySelector('p')).fontSize,sized:s&&getComputedStyle(s).fontSize,preview:(()=>{const el=Array.from(document.querySelectorAll('#preview span')).find(x=>x.textContent==='기본');return el&&getComputedStyle(el).fontSize;})()}})()`);
  await run(`window.mount(${JSON.stringify(sizeBlocks)},false,${JSON.stringify(sizeBlocks)})`); await waitEditor(); await pause(250);
  let font = await editorFont();
  check(font.p === '15px' && font.sized === '20px' && font.preview === '15px', '[2026-11-17 2] TEXT editor and preview share the explicit 15px default; sized text stays 20: ' + JSON.stringify(font));
  await run(`window.editor().setData('<p>새 글자</p>')`); await pause(150);
  check(await run(`JSON.stringify(window.lastChange.blocks)`) === JSON.stringify([{alignment:'LEFT',runs:[{text:'새 글자'}]}]), '[2026-11-17 2] The default size is not stored as a run size');
  await run(`window.mount(${JSON.stringify(sizeBlocks)},false,null,{compact:true})`); await waitEditor(); await pause(250);
  font = await editorFont();
  check(font.p === '14px' && font.sized === '20px', '[2026-11-17 2] Compact (description) editor uses the 14px default: ' + JSON.stringify(font));
  // TODO28 후속: 폐쇄망 사용자 지정 글꼴 — 등록(웹 CSS 별칭 + Windows 패밀리 이름), 선택·저장·재편집·미리보기, 기존 ID 호환, 미등록 이름 보존, 형식 오류.
  const reg = await run(`JSON.stringify(window.registerPopupRichFonts([
    {family:'YouandiNewKr Text',css:'"YouandiNewKrText", sans-serif',label:'유앤아이 본문'},
    {family:'YouandiNewKr Title',css:'YouandiNewKrTitle'},
    {family:'Arial, sans-serif',css:'Arial'},{family:'Malgun Gothic',css:'x'},{family:'YouandiNewKr Text',css:'dup'},{family:'NoCss',css:' '}]))`);
  check(reg === JSON.stringify([{id:'YouandiNewKr Text',css:'YouandiNewKrText, sans-serif',label:'유앤아이 본문'},{id:'YouandiNewKr Title',css:'YouandiNewKrTitle',label:'YouandiNewKr Title'}]),
    '[28] registration keeps valid family+css pairs (canonical css) and drops CSS-list names, built-in family names, duplicates and empty css: ' + reg);
  const names = await run(`JSON.stringify(['Comic Sans MS','유앤아이 새 Title','a'.repeat(64),'Arial, sans-serif','C:\\a.ttf','url(x)',' Gulim','','a'.repeat(65),'A\u0001','#x'].map(window.isRichFontName))`);
  check(names === JSON.stringify([true,true,true,false,false,false,false,false,false,false,false]), '[28] font name rule matches server/WPF: ' + names);
  const fontBlocks = [{alignment:'LEFT',runs:[{text:'기존',font:'Batang'},{text:'본문',font:'YouandiNewKr Text',bold:true},{text:'미등록',font:'Other Font'},{text:'기본'}]}];
  await run(`window.mount(${JSON.stringify(fontBlocks)},false,${JSON.stringify(fontBlocks)})`); await waitEditor(); await pause(250);
  await run(`(()=>{const e=window.editor();e.model.change(w=>w.insertText('끝',e.model.createPositionAt(e.model.document.getRoot().getChild(0),'end')));})()`); await pause(150);
  const kept = (await blocks())[0].runs;
  check(JSON.stringify(kept.map(r => [r.text, r.font ?? null, r.bold ?? false])) === JSON.stringify([['기존','Batang',false],['본문','YouandiNewKr Text',true],['미등록','Other Font',false],['기본끝',null,false]]),
    '[28] built-in name, registered family and unregistered name survive re-edit unchanged: ' + JSON.stringify(kept));
  const css = await run(`(()=>{const f=t=>{const el=Array.from(document.querySelectorAll('#preview span')).find(x=>x.textContent===t);return el&&getComputedStyle(el).fontFamily;};return {legacy:f('기존'),reg:f('본문'),other:f('미등록'),plain:f('기본')};})()`);
  check(css.legacy.includes('Batang') && css.reg === 'YouandiNewKrText, sans-serif' && css.other.replace(/["']/g,'') === 'Other Font' && /^YouandiModern,/.test(css.plain) && !/YouandiNewKr|Other|Batang/.test(css.plain),
    '[28] preview uses the registered CSS alias for a family name, built-in css for built-in names, the name itself for unregistered fonts, the preview default font (TODO61-24) for runs without a font: ' + JSON.stringify(css));
  // TODO61-24: 편집 본문 기본 글꼴 = 미리보기 기본 글꼴(CKEditor 자체 Helvetica·Arial 아님). 고른 글꼴 구간은 그대로, 툴바는 CKEditor 글꼴 유지.
  const editorFonts = await run(`(()=>{const ff=e=>e&&getComputedStyle(e).fontFamily;const p=document.querySelector('.ck-editor__editable p');
    const legacy=Array.from(document.querySelectorAll('.ck-editor__editable span')).find(x=>x.textContent==='기존');
    const preview=Array.from(document.querySelectorAll('#preview span')).find(x=>x.textContent==='기본끝'||x.textContent==='기본');
    return {plain:ff(p),legacy:ff(legacy),preview:ff(preview),toolbar:ff(document.querySelector('.ck-toolbar'))};})()`);
  check(editorFonts.plain === editorFonts.preview && /^YouandiModern,/.test(editorFonts.plain) && /Batang/.test(editorFonts.legacy) && !/YouandiModern/.test(editorFonts.toolbar),
    '[61-24] editor body default font matches the preview default, chosen font kept, toolbar unchanged: ' + JSON.stringify(editorFonts));
  await run(`window.select(0,4,6)`); await pause(100);
  await run(`document.querySelector('.ck-editor__editable').dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true,button:2,clientX:100,clientY:100}))`); await pause(200);
  const opts = await run(`Array.from(document.querySelectorAll('select[aria-label^="글꼴"] option')).map(o=>o.value+'|'+o.textContent)`);
  check(['Malgun Gothic|맑은 고딕','YouandiNewKr Text|유앤아이 본문','YouandiNewKr Title|YouandiNewKr Title','Other Font|Other Font (미등록)'].every(o => opts.includes(o)),
    '[28] font select lists built-in, registered and the unregistered name from the data: ' + JSON.stringify(opts));
  check(await run(`document.querySelector('select[aria-label^="글꼴"]').value`) === 'Other Font', '[28] font select shows the unregistered font of the selection');
  await run(`(()=>{const s=document.querySelector('select[aria-label^="글꼴"]');Object.getOwnPropertyDescriptor(HTMLSelectElement.prototype,'value').set.call(s,'YouandiNewKr Title');s.dispatchEvent(new Event('change',{bubbles:true}));})()`); await pause(150);
  const picked = (await blocks())[0].runs.find(r => r.text === '미등');
  check(picked && picked.font === 'YouandiNewKr Title', '[28] choosing a registered font stores the Windows family name: ' + JSON.stringify((await blocks())[0].runs));
  await run(`document.body.click()`); await pause(100);
  const pasted = await run(`JSON.stringify(window.htmlToBlocks('<p><span style="font-family:Calibri">a</span><span style="font-family:YouandiNewKrText, sans-serif">b</span></p>')[0].runs)`);
  check(pasted === JSON.stringify([{text:'a'},{text:'b',font:'YouandiNewKr Text'}]), '[28] pasted unknown CSS fonts are dropped; a registered alias maps back to its family: ' + pasted);
  const readBack = await run(`JSON.stringify(window.readTextBlocks([{alignment:'LEFT',runs:[{text:'a',font:'Other Font'},{text:'b',font:'Arial, serif'},{text:'c',font:'Gulim'},{text:'d',font:5}]}])[0].runs)`);
  check(readBack === JSON.stringify([{text:'a',font:'Other Font'},{text:'b'},{text:'c',font:'Gulim'},{text:'d'}]), '[28] readTextBlocks keeps valid names (built-in included), drops malformed fonts: ' + readBack);
  // [TODO28-16] 폐쇄망 globalStyle의 `em, i { font-style: normal }`(+ strong 굵기 리셋)를 켠 상태에서도 편집기 기울임·굵게가 보이고, 저장·미리보기와 일치한다.
  await run(`(()=>{const s=document.createElement('style');s.id='global-reset-16';s.textContent='em, i { font-style: normal; } strong, b { font-weight: normal; }';document.head.appendChild(s);
    const probe=document.createElement('i');probe.id='probe-16';probe.textContent='x';document.body.appendChild(probe);})()`);
  check(await run(`getComputedStyle(document.getElementById('probe-16')).fontStyle`) === 'normal', '[28-16] the global em/i reset is active outside the editor');
  const italicBlocks = [{alignment:'LEFT',runs:[{text:'일반'},{text:'기울임',italic:true},{text:'굵게기울임',bold:true,italic:true,font:'YouandiNewKr Text'},{text:'끝'}]}];
  await run(`window.mount(${JSON.stringify(italicBlocks)},false,${JSON.stringify(italicBlocks)})`); await waitEditor(); await pause(250);
  const styleOf = `(sel,t)=>{const el=Array.from(document.querySelectorAll(sel)).filter(x=>x.textContent===t).pop();if(!el)return null;const c=getComputedStyle(el);return [c.fontStyle,c.fontWeight,c.fontFamily].join('|');}`;
  const editorStyles = await run(`(()=>{const f=${styleOf};return {i:f('.ck-content i','기울임'),bi:f('.ck-content *','굵게기울임'),plain:f('.ck-content p','일반기울임굵게기울임끝')};})()`);
  check(editorStyles.i?.startsWith('italic|') && /^italic\|700\|/.test(editorStyles.bi ?? '') && editorStyles.bi.includes('YouandiNewKrText'),
    '[28-16] editor shows italic and bold+italic with the registered font despite the global reset: ' + JSON.stringify(editorStyles));
  const previewStyles = await run(`(()=>{const f=${styleOf};return {i:f('#preview span','기울임'),bi:f('#preview span','굵게기울임'),plain:f('#preview span','일반')};})()`);
  check(previewStyles.i?.startsWith('italic|') && /^italic\|700\|YouandiNewKrText/.test(previewStyles.bi ?? '') && previewStyles.plain?.startsWith('normal|'),
    '[28-16] preview matches the editor (inline style is unaffected by the reset): ' + JSON.stringify(previewStyles));
  await run(`window.select(0,0,2)`); await run(`window.editor().execute('italic')`); await pause(150);
  let runs16 = (await blocks())[0].runs;
  check(runs16[0].text === '일반기울임' && runs16[0].italic === true && !runs16[0].bold && runs16[1].text === '굵게기울임' && runs16[1].bold && runs16[1].italic && runs16[1].font === 'YouandiNewKr Text' && runs16[2].text === '끝' && !runs16[2].italic,
    '[28-16] turning italic on merges with the neighbour italic run and leaves other runs untouched: ' + JSON.stringify(runs16));
  check(await run(`(()=>{const el=document.querySelector('.ck-content i');return el&&el.textContent.startsWith('일반')&&getComputedStyle(el).fontStyle==='italic';})()`), '[28-16] newly italicised text is shown italic in the editor');
  await run(`window.select(0,0,5)`); await run(`window.editor().execute('italic')`); await pause(150);
  runs16 = (await blocks())[0].runs;
  check(runs16[0].text === '일반기울임' && runs16[0].italic === undefined && runs16[1].italic === true && runs16[1].bold === true && runs16[1].font === 'YouandiNewKr Text',
    '[28-16] turning italic off returns to upright (italic omitted) and keeps the bold+italic custom-font run: ' + JSON.stringify(runs16));
  await run(`window.select(0,5,10)`); await run(`window.editor().execute('bold')`); await pause(150);
  runs16 = (await blocks())[0].runs;
  check(runs16[1].text === '굵게기울임' && !runs16[1].bold && runs16[1].italic === true && runs16[1].font === 'YouandiNewKr Text',
    '[28-16] toggling bold keeps the selected font family and italic: ' + JSON.stringify(runs16));
  const nested = await run(`JSON.stringify(window.htmlToBlocks('<p><i><strong><span style="font-family:YouandiNewKrText, sans-serif">a</span></strong></i><span style="font-family:YouandiNewKrText, sans-serif"><strong><em>b</em></strong></span><b><span style="font-family:YouandiNewKrText, sans-serif"><i>c</i></span></b></p>')[0].runs)`);
  check(nested === JSON.stringify([{text:'abc',italic:true,bold:true,font:'YouandiNewKr Text'}]), '[28-16] span/strong/em nesting order does not change the run: ' + nested);
  const roundTrip = await run(`(()=>{const b=[{alignment:'LEFT',runs:[{text:'a',bold:true,italic:true,font:'YouandiNewKr Text'},{text:'b',italic:true}]}];return JSON.stringify(window.htmlToBlocks(window.blocksToHtml(b))[0].runs)===JSON.stringify(b[0].runs);})()`);
  check(roundTrip, '[28-16] blocksToHtml → htmlToBlocks keeps font, bold and italic');
  await run(`document.getElementById('global-reset-16').remove();document.getElementById('probe-16').remove()`);
  // [28-globalStyle] 폐쇄망 전역 CSS 재현본(2026-11-25 캡처: body 700·12px, .ck-content * 400, .ck-content strong 700, .ck-content em/i initial)을
  // 넣은 상태에서 편집기와 미리보기의 일반·굵게·기울임·굵게+기울임·글꼴+굵게 표시를 확인한다.
  await run(`(()=>{const s=document.createElement('style');s.id='closed-net-global-25';s.textContent=window.closedNetGlobalStyle('on');document.head.appendChild(s);})()`);
  check(await run(`getComputedStyle(document.body).fontWeight`) === '700', '[28-globalStyle] closed-net body font-weight 700 is active');
  const gBlocks = [{alignment:'LEFT',runs:[{text:'g일반'},{text:'g굵게',bold:true},{text:'g기울임',italic:true},{text:'g굵기울',bold:true,italic:true},{text:'g글꼴굵게',bold:true,font:'YouandiNewKr Text'},{text:'g글꼴굵기울',bold:true,italic:true,font:'YouandiNewKr Text'}]}];
  await run(`window.mount(${JSON.stringify(gBlocks)},false,${JSON.stringify(gBlocks)})`); await waitEditor(); await pause(250);
  // 글자가 들어 있는 텍스트 노드의 부모 요소(실제로 그 글자를 그리는 요소)의 계산값을 본다.
  const leafStyle = `(scope,t)=>{const root=document.querySelector(scope);if(!root)return null;const w=document.createTreeWalker(root,NodeFilter.SHOW_TEXT);let n;
    while((n=w.nextNode())){const i=n.data.indexOf(t);if(i>=0&&!n.data.slice(i+t.length).startsWith('굵')&&!n.data.slice(i+t.length).startsWith('기')){const c=getComputedStyle(n.parentElement);return c.fontStyle+'/'+c.fontWeight;}}return null;}`;
  const gTexts = ['g일반','g굵게','g기울임','g굵기울','g글꼴굵게','g글꼴굵기울'];
  const gExpect = ['normal/400','normal/700','italic/400','italic/700','normal/700','italic/700'];
  // #rich-blocks-preview(단독 PopupRichBlocks 인라인 모드)는 지정 없는 굵기를 바깥에서 이어받는 설계라 제외. 실제 배치는 verify-popup-preview-61이 전역 CSS 전후로 비교한다.
  for (const scope of ['.ck-content', '#preview']) {
    const got = await run(`(()=>{const f=${leafStyle};return ${JSON.stringify(gTexts)}.map(t=>f(${JSON.stringify(scope)},t));})()`);
    check(JSON.stringify(got) === JSON.stringify(gExpect), `[28-globalStyle] ${scope} shows plain/bold/italic/bold+italic/font+bold as saved under the closed-net global CSS: ` + JSON.stringify(got));
  }
  const gRuns = await run(`JSON.stringify(window.htmlToBlocks(window.editor().getData())[0].runs)`);
  const sortRun = (r) => JSON.stringify(Object.keys(r).sort().map(k => [k, r[k]]));
  check(JSON.parse(gRuns).map(sortRun).join() === gBlocks[0].runs.map(sortRun).join(), '[28-globalStyle] the editor keeps the saved runs: ' + gRuns);
  await run(`document.getElementById('closed-net-global-25').remove()`);
  // [TODO28-15] 별칭 하나에 굵기별 @font-face + src: local(...)를 연결한 폐쇄망 구조를 로컬 Windows 글꼴로 재현하고, 브라우저가 실제로 고른 서체를 기록한다.
  // 같은 패밀리(Arial Regular/Bold), 굵기별 다른 패밀리(Georgia/Arial Bold), Modern형(200·300·500·700, 400 없음), NewKr형(300·400·500, 700 없음).
  // WPF 쪽 실제 서체는 scripts/RichTextTests CheckFontWeight28_15가 같은 구성을 측정한다. 결과: .offline-verify/rich49/font-weight-28-15.json
  await send('DOM.enable'); await send('CSS.enable'); await send('DOM.getDocument', {depth: 0});
  await run(`(()=>{const s=document.createElement('style');s.id='faces-15';s.textContent=[
    ['PopTestSame',400,'Arial'],['PopTestSame',700,'Arial Bold'],['PopTestSplit',400,'Georgia'],['PopTestSplit',700,'Arial Bold'],
    ['PopTestModern',200,'Segoe UI Light'],['PopTestModern',300,'Segoe UI Semilight'],['PopTestModern',500,'Segoe UI Semibold'],['PopTestModern',700,'Segoe UI Bold'],
    ['PopTestNewKr',300,'Segoe UI Semilight'],['PopTestNewKr',400,'Segoe UI'],['PopTestNewKr',500,'Segoe UI Semibold']]
    .map(([f,w,l])=>"@font-face{font-family:"+f+";font-weight:"+w+";src:local('"+l+"')}").join(' ');document.head.appendChild(s);})()`);
  await run(`window.registerPopupRichFonts([{family:'Arial',css:'PopTestSame, sans-serif',label:'같은 패밀리'},{family:'Georgia',css:'PopTestSplit, serif',label:'다른 패밀리'},
    {family:'Segoe UI',css:'PopTestModern, sans-serif',label:'Modern형'},{family:'Segoe UI Semilight',css:'PopTestNewKr, sans-serif',label:'NewKr형'}])`);
  const weightFonts = [['same','Arial'],['split','Georgia'],['modern','Segoe UI'],['newkr','Segoe UI Semilight']];
  const weightBlocks = [{alignment:'LEFT',runs:weightFonts.flatMap(([k,f])=>[{text:k+'R',font:f},{text:' | '},{text:k+'B',font:f,bold:true},{text:' | '}])}];
  await run(`window.mount(${JSON.stringify(weightBlocks)},false,${JSON.stringify(weightBlocks)})`); await waitEditor(); await pause(300);
  await run('document.fonts.ready');
  const usedFont = async (scope, text) => {
    const {result} = await send('Runtime.evaluate', {expression: `Array.from(document.querySelectorAll(${JSON.stringify(scope + ' *')})).filter(x=>x.textContent.trim()===${JSON.stringify(text.trim())}).pop()`});
    if (!result.objectId) return null;
    const {nodeId} = await send('DOM.requestNode', {objectId: result.objectId});
    const {fonts} = await send('CSS.getPlatformFontsForNode', {nodeId});
    return fonts.map(f => f.postScriptName || f.familyName).join(';');
  };
  const measured = {};
  for (const [k] of weightFonts) for (const w of ['R','B']) measured[k+w] = {editor: await usedFont('.ck-content', k+w), preview: await usedFont('#preview', k+w)};
  fs.writeFileSync(path.join(output, 'font-weight-28-15.json'), JSON.stringify(measured, null, 2));
  console.log('[28-15] browser faces ' + JSON.stringify(measured));
  check(Object.values(measured).every(m => m.editor && m.editor === m.preview), '[28-15] editor and preview pick the same face for every alias/weight: ' + JSON.stringify(measured));
  check(/Arial(MT|-)?$|ArialMT/.test(measured.sameR.preview) && /Arial-BoldMT/.test(measured.sameB.preview), '[28-15] same-family alias: Regular → Arial, Bold → Arial Bold');
  check(/Georgia$/.test(measured.splitR.preview) && /Arial-BoldMT/.test(measured.splitB.preview), '[28-15] split alias: Regular → Georgia, Bold → Arial Bold (another family)');
  const stored15 = (await blocks())?.[0]?.runs ?? null;
  await run(`(()=>{const e=window.editor();e.model.change(w=>w.insertText('.',e.model.createPositionAt(e.model.document.getRoot().getChild(0),'end')));})()`); await pause(150);
  const kept15 = (await blocks())[0].runs.map(r => [r.text.trim(), r.font ?? null, r.bold ?? false]);
  const want15 = weightBlocks[0].runs.map(r => [r.text.trim(), r.font ?? null, r.bold ?? false]); want15[want15.length - 1][0] = '| .';
  check(JSON.stringify(kept15) === JSON.stringify(want15),
    '[28-15] re-edit keeps the Windows family name and bold for every alias (contract font+bold): ' + JSON.stringify(kept15) + ' ' + JSON.stringify(stored15));
  await run(`document.getElementById('faces-15').remove()`);
  // 2026-11-24 faces 등록: 전역 CSS 별칭 대신 일반(400)·굵게(700) 서체를 직접 지정하면 팝업 전용 @font-face(PopupRichFaceN)를 만들고,
  // 편집기·미리보기가 지정한 서체를 그대로 쓴다. 일부러 다른 패밀리(일반 Georgia, 굵게 Arial Bold)로 지정해 지정값을 따르는지 확인한다.
  // 저장값은 family(WPF 패밀리 이름)와 bold 그대로다. bold가 없으면 700 규칙을 만들지 않는다. 형식이 틀린 서체 이름은 등록하지 않는다.
  const facesReg = await run(`JSON.stringify(window.registerPopupRichFonts([
    {family:'Georgia',label:'지정 서체',faces:{regular:'Georgia',bold:'Arial Bold'}},
    {family:'Segoe UI',faces:{regular:'Segoe UI'}},
    {family:'Bad Face',faces:{regular:'Bad, Face'}},
    {family:'Css Font',css:'Arial'}]))`);
  check(facesReg === JSON.stringify([{id:'Georgia',css:'PopupRichFace0, sans-serif',label:'지정 서체'},{id:'Segoe UI',css:'PopupRichFace1, sans-serif',label:'Segoe UI'},{id:'Css Font',css:'Arial',label:'Css Font'}]),
    '[faces] faces registration makes a popup-only alias, keeps css registration, drops malformed face names: ' + facesReg);
  const faceStyle = await run(`document.getElementById('popup-rich-font-faces').textContent`);
  check(faceStyle.includes('font-family:"PopupRichFace0";font-style:normal;font-weight:400;src:local("Georgia")') && faceStyle.includes('font-weight:700;src:local("Arial Bold")')
    && faceStyle.includes('PopupRichFace1";font-style:normal;font-weight:400;src:local("Segoe UI")') && !faceStyle.includes('PopupRichFace1";font-style:normal;font-weight:700'),
    '[faces] @font-face rules map 400 → regular and 700 → bold only when given: ' + faceStyle);
  const faceBlocks = [{alignment:'LEFT',runs:[{text:'faceR',font:'Georgia'},{text:' | '},{text:'faceB',font:'Georgia',bold:true}]}];
  await run(`window.mount(${JSON.stringify(faceBlocks)},false,${JSON.stringify(faceBlocks)})`); await waitEditor(); await pause(300);
  await run('document.fonts.ready');
  const faceMeasured = {R: {editor: await usedFont('.ck-content', 'faceR'), preview: await usedFont('#preview', 'faceR')},
    B: {editor: await usedFont('.ck-content', 'faceB'), preview: await usedFont('#preview', 'faceB')}};
  check(faceMeasured.R.editor === faceMeasured.R.preview && faceMeasured.B.editor === faceMeasured.B.preview
    && /Georgia$/.test(faceMeasured.R.preview) && /Arial-BoldMT/.test(faceMeasured.B.preview),
    '[faces] editor and preview use the specified faces: regular Georgia, bold Arial Bold: ' + JSON.stringify(faceMeasured));
  await run(`(()=>{const e=window.editor();e.model.change(w=>w.insertText('.',e.model.createPositionAt(e.model.document.getRoot().getChild(0),'end')));})()`); await pause(150);
  const faceKept = (await blocks())[0].runs.map(r => [r.text.trim(), r.font ?? null, r.bold ?? false]);
  check(JSON.stringify(faceKept) === JSON.stringify([['faceR','Georgia',false],['|',null,false],['faceB.','Georgia',true]]) || JSON.stringify(faceKept) === JSON.stringify([['faceR','Georgia',false],['|',null,false],['faceB','Georgia',true],['.',null,false]]),
    '[faces] re-edit stores family name + bold (WPF contract unchanged): ' + JSON.stringify(faceKept));
  await run(`window.registerPopupRichFonts([])`);
  check(await run(`document.getElementById('popup-rich-font-faces').textContent`) === '', '[faces] re-registering without faces clears the popup-only @font-face rules');
  check(errors.length===0,'[62] no browser runtime errors: '+errors.join(' | '));
  const finalShot = await send('Page.captureScreenshot', {format:'png'});
  fs.writeFileSync(path.join(output,'preview-62.png'),Buffer.from(finalShot.data,'base64'));
  console.log('PASS: ' + checks + ' rich text 49/62 checks');
})().catch(error => {console.error(error); process.exitCode = 1;}).finally(() => {socket?.close(); browser?.kill(); server?.close();});
