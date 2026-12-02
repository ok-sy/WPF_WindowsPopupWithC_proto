/*
 * POL-15-01 : 배포 범위 (TODO14 후속, 2026-12-02)
 * ■ 폐쇄망 반입본 소스 주석 간략화·검증
 * - in : 반입 묶음 폴더(2-zero-rule-web·3-popup-frameWork, export-offline-package.ps1이 worktree에서 복사한 사본)
 * - out: 같은 폴더를 제자리에서 고친 사본 + 보고서(COMMENTS-<묶음>.txt). 저장소 작업 트리·Git 원본은 읽지도 쓰지도 않는다.
 *
 * 이유: 로컬·Git 원본은 설계 근거·이력을 담은 상세 주석을 유지하고, 폐쇄망에 전달하는 소스는 주석 위치마다
 *       기능 설명 1~2줄만 남긴다. 실행 EXE에는 주석이 들어가지 않으므로 대상은 전달 소스뿐이다.
 *
 * 규칙(주석 덩어리 단위)
 *   - 덩어리: 한 줄을 통째로 차지하는 // 주석이 이어진 줄들, /// 문서 주석이 이어진 줄들, 여러 줄 블록 주석(/* *\/, <!-- -->) 하나.
 *     코드 뒤에 붙은 주석(같은 줄에 코드가 있음)은 건드리지 않는다.
 *   - 내용 줄이 MAX(기본 2) 이하이면 그대로 둔다. 넘으면 앞의 MAX줄만 남기고 나머지 줄을 지운다.
 *   - 블록 주석은 여는 줄·닫는 줄을 항상 남기고 가운데 줄만 지운다(구문이 깨지지 않게). /// 문서 주석은 XML 태그가 있는 줄을 항상 남긴다.
 *   - 예외(지우지 않음): [실연동]·[옵션]·[주의]·[보안]·[필수] 표식, 보안·라이선스·저작권·특허가 든 줄은 MAX를 넘어도 남긴다.
 *     eslint·@ts-·prettier·ReSharper·auto-generated·/// <reference> 같은 도구 지시어가 든 덩어리는 통째로 둔다.
 *   - --keep <경로 접두사>: 그 아래 파일은 고치지 않는다(인계 샘플처럼 주석이 곧 전달물인 파일).
 *   - --baseline <폴더>: 같은 상대 경로의 기준 파일(업스트림 원본)에 이미 있던 주석 덩어리는 고치지 않는다.
 *     웹 M(수정) 파일의 원래 주석까지 바꾸면 폐쇄망 diff가 불필요하게 커지기 때문이다.
 *   - 대상 확장자: .cs .xaml(WPF), .ts .tsx(웹). 설정 파일(json)·스크립트(ps1)·문서는 대상이 아니다.
 *
 * 주석 위치는 C#·XAML은 이 파일의 스캐너(문자열·verbatim·raw·보간 문자열 보호), TS/TSX는 TypeScript 파서로 찾는다.
 * 검증(verify): 원본 사본과 결과를 비교해 대상 파일은 "주석을 뺀 코드"가 같아야 하고(TS는 TypeScript 토큰 열 비교),
 *   대상이 아닌 파일은 바이트가 같아야 하며 파일 목록도 같아야 한다. C#·XAML은 이와 별도로
 *   export-offline-package.ps1이 원본·결과를 각각 빌드해 DLL 해시가 같은지 확인한다.
 *
 * [사용]
 *   node scripts/simplify-export-comments.cjs simplify --root <묶음 폴더> [--keep <접두사>]... [--baseline <폴더>] [--max 2] --report <파일> [--ts <typescript 모듈 경로>]
 *   node scripts/simplify-export-comments.cjs verify --orig <원본 사본 폴더> --root <결과 폴더> [--ts <typescript 모듈 경로>]
 * 오류(해석 실패·미지원 구문·검증 불일치)가 하나라도 있으면 종료 코드 1. 반입 스크립트는 이때 패키지 생성을 중단한다.
 */
'use strict';
const fs = require('fs');
const path = require('path');

const TARGET_EXT = new Set(['.cs', '.xaml', '.ts', '.tsx']);
const MARKER = /\[(실연동[^\]]*|옵션|주의|보안|필수)\]|보안|라이선스|license|copyright|저작권|특허/i;
const DIRECTIVE = /eslint-|@ts-|prettier-ignore|istanbul ignore|c8 ignore|biome-ignore|webpackChunkName|ReSharper|auto-generated|tslint:|@jsx|@refresh|@license|@preserve|<reference\b|<amd-|#pragma|nullable /i;

function parseArgs(argv) {
  const opts = { mode: argv[0], keep: [], max: 2 };
  for (let i = 1; i < argv.length; i++) {
    const a = argv[i], v = argv[i + 1];
    if (a === '--root') { opts.root = v; i++; }
    else if (a === '--orig') { opts.orig = v; i++; }
    else if (a === '--keep') { opts.keep.push(v.replace(/\\/g, '/')); i++; }
    else if (a === '--baseline') { opts.baseline = v; i++; }
    else if (a === '--max') { opts.max = Number(v); i++; }
    else if (a === '--report') { opts.report = v; i++; }
    else if (a === '--ts') { opts.ts = v; i++; }
    else throw new Error(`알 수 없는 인자: ${a}`);
  }
  if (!['simplify', 'verify'].includes(opts.mode) || !opts.root) throw new Error('사용: simplify|verify --root <폴더> ...');
  if (opts.mode === 'verify' && !opts.orig) throw new Error('verify에는 --orig가 필요합니다.');
  return opts;
}

function listFiles(root) {
  const out = [];
  (function walk(dir) {
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
      const p = path.join(dir, e.name);
      if (e.isDirectory()) walk(p); else out.push(path.relative(root, p).replace(/\\/g, '/'));
    }
  })(root);
  return out.sort();
}

function readText(file) {
  const buf = fs.readFileSync(file);
  const bom = buf.length >= 3 && buf[0] === 0xef && buf[1] === 0xbb && buf[2] === 0xbf;
  const text = buf.slice(bom ? 3 : 0).toString('utf8');
  if (Buffer.from(text, 'utf8').length !== buf.length - (bom ? 3 : 0)) throw new Error('UTF-8이 아닌 파일');
  return { bom, text };
}

function writeText(file, bom, text) {
  const body = Buffer.from(text, 'utf8');
  fs.writeFileSync(file, bom ? Buffer.concat([Buffer.from([0xef, 0xbb, 0xbf]), body]) : body);
}

/* ---------- 주석 위치 찾기 ---------- */

// C#: // · /* */ 주석 범위. 일반·verbatim(@)·보간($, 구멍 안 코드 재귀)·raw(""" 이상) 문자열과 문자 리터럴을 건너뛴다.
function csComments(s) {
  const out = [];
  const n = s.length;
  function fail(i, why) { throw new Error(`C# 해석 실패(${why}) 위치 ${i}`); }
  function scanCode(i, inHole) {
    let depth = 0;
    while (i < n) {
      const c = s[i];
      if (inHole) {
        if (c === '{') depth++;
        else if (c === '}') { if (depth === 0) return i; depth--; }
      }
      if (c === '/' && s[i + 1] === '/') {
        let j = s.indexOf('\n', i); if (j < 0) j = n; if (s[j - 1] === '\r') j--;
        out.push({ pos: i, end: j, kind: s[i + 2] === '/' && s[i + 3] !== '/' ? 'doc' : 'line' });
        i = j; continue;
      }
      if (c === '/' && s[i + 1] === '*') {
        const j = s.indexOf('*/', i + 2); if (j < 0) fail(i, '닫히지 않은 블록 주석');
        out.push({ pos: i, end: j + 2, kind: 'block' }); i = j + 2; continue;
      }
      const m = /^(\$*)(@?)(\$*)("+)/.exec(s.slice(i, i + 16));
      if (m) {
        const dollars = m[1].length + m[3].length;
        const verbatim = m[2] === '@';
        const prefix = m[1].length + m[2].length + m[3].length;
        const quotes = verbatim ? 1 : m[4].length; // verbatim은 raw가 될 수 없다(@"""" = 따옴표 하나를 담은 문자열)
        let k = i + prefix + (quotes >= 3 ? quotes : 1);
        if (quotes >= 3) { // raw string literal
          const close = '"'.repeat(quotes);
          while (k < n) {
            if (s.startsWith(close, k)) { k += quotes; while (s[k] === '"') k++; break; }
            if (dollars > 0 && s[k] === '{') {
              let r = 0; while (s[k + r] === '{') r++;
              if (r >= dollars) { k = scanCode(k + r, true); if (s[k] !== '}') fail(k, 'raw 보간'); while (s[k] === '}') k++; continue; }
              k += r; continue;
            }
            k++;
          }
          i = k; continue;
        }
        if (quotes === 2) { i = k + 1; continue; } // 빈 문자열 ""
        // 일반·verbatim 문자열(보간 포함). k는 여는 따옴표 바로 뒤.
        while (k < n) {
          const d = s[k];
          if (verbatim && d === '"') { if (s[k + 1] === '"') { k += 2; continue; } k++; break; }
          if (!verbatim && d === '\\') { k += 2; continue; }
          if (!verbatim && d === '"') { k++; break; }
          if (!verbatim && d === '\n') fail(k, '줄바꿈 전에 끝나지 않은 문자열');
          if (dollars > 0 && d === '{') {
            if (s[k + 1] === '{') { k += 2; continue; }
            k = scanCode(k + 1, true); if (s[k] !== '}') fail(k, '보간 구멍'); k++; continue;
          }
          if (dollars > 0 && d === '}' && s[k + 1] === '}') { k += 2; continue; }
          k++;
        }
        i = k; continue;
      }
      if (c === '\'') {
        let k = i + 1;
        while (k < n && s[k] !== '\'') { if (s[k] === '\\') k++; if (s[k] === '\n') fail(k, '문자 리터럴'); k++; }
        i = k + 1; continue;
      }
      i++;
    }
    if (inHole) fail(i, '닫히지 않은 보간 구멍');
    return i;
  }
  scanCode(0, false);
  return out;
}

function xamlComments(s) {
  const out = [];
  let i = 0;
  while (i < s.length) {
    const cdata = s.indexOf('<![CDATA[', i);
    const com = s.indexOf('<!--', i);
    if (com < 0) break;
    if (cdata >= 0 && cdata < com) { const e = s.indexOf(']]>', cdata); if (e < 0) throw new Error('CDATA 닫힘 없음'); i = e + 3; continue; }
    const e = s.indexOf('-->', com + 4);
    if (e < 0) throw new Error('XAML 주석 닫힘 없음');
    out.push({ pos: com, end: e + 3, kind: 'xml' });
    i = e + 3;
  }
  return out;
}

let tsModule = null;
function loadTs(p) {
  if (!tsModule) tsModule = require(path.resolve(p || 'zero-rule-web/node_modules/typescript'));
  return tsModule;
}

function tsSource(file, text, tsPath) {
  const ts = loadTs(tsPath);
  const kind = file.endsWith('.tsx') ? ts.ScriptKind.TSX : ts.ScriptKind.TS;
  const sf = ts.createSourceFile(file, text, ts.ScriptTarget.Latest, true, kind);
  if (sf.parseDiagnostics && sf.parseDiagnostics.length) {
    const d = sf.parseDiagnostics[0];
    throw new Error(`TS 구문 오류: ${ts.flattenDiagnosticMessageText(d.messageText, ' ')} (위치 ${d.start})`);
  }
  return { ts, sf };
}

// TS 파서의 잎 토큰마다 앞쪽 trivia에서 주석 범위를 모은다(JSDoc 노드·JSX 텍스트 안은 보지 않는다).
function tsLeaves(ts, sf) {
  const leaves = [];
  (function visit(node) {
    if (node.kind >= ts.SyntaxKind.FirstJSDocNode && node.kind <= ts.SyntaxKind.LastJSDocNode) return;
    const kids = node.getChildren(sf);
    if (kids.length === 0) { leaves.push(node); return; }
    kids.forEach(visit);
  })(sf);
  return leaves;
}

function tsComments(file, text, tsPath) {
  const { ts, sf } = tsSource(file, text, tsPath);
  const seen = new Map();
  for (const leaf of tsLeaves(ts, sf)) {
    if (leaf.kind === ts.SyntaxKind.JsxText || leaf.kind === ts.SyntaxKind.JsxTextAllWhiteSpaces) continue;
    for (const r of ts.getLeadingCommentRanges(text, leaf.pos) || []) {
      if (seen.has(r.pos)) continue;
      const single = r.kind === ts.SyntaxKind.SingleLineCommentTrivia;
      seen.set(r.pos, { pos: r.pos, end: r.end, kind: single ? (text.startsWith('///', r.pos) ? 'tsdoc' : 'line') : 'block' });
    }
  }
  return [...seen.values()].sort((a, b) => a.pos - b.pos);
}

function findComments(file, text, tsPath) {
  const ext = path.extname(file).toLowerCase();
  if (ext === '.cs') return csComments(text);
  if (ext === '.xaml') return xamlComments(text);
  return tsComments(file, text, tsPath);
}

/* ---------- 간략화 ---------- */

function lineStarts(text) {
  const starts = [0];
  for (let i = 0; i < text.length; i++) if (text[i] === '\n') starts.push(i + 1);
  return starts;
}

function lineOf(starts, pos) {
  let lo = 0, hi = starts.length - 1;
  while (lo < hi) { const mid = (lo + hi + 1) >> 1; if (starts[mid] <= pos) lo = mid; else hi = mid - 1; }
  return lo;
}

function lineText(text, starts, k) {
  const end = k + 1 < starts.length ? starts[k + 1] : text.length;
  return text.slice(starts[k], end).replace(/\r?\n$/, '');
}

// 주석 한 줄에서 표식(//, ///, /*, *, */, <!--, -->)을 빼고 남는 설명 글.
function contentOf(line) {
  return line.replace(/^\s*(\/\/\/?|\/\*+|\*\/|\*|<!--)?/, '').replace(/(\*\/|-->)\s*\}?\s*$/, '').trim();
}

function simplifyText(text, comments, max, baselineText) {
  const starts = lineStarts(text);
  const drop = new Set();
  const groups = [];
  let kept = 0;
  const norm = (t) => t.replace(/\s+/g, ' ').trim();
  // 1) 덩어리 만들기
  let current = null;
  for (const c of comments) {
    const sl = lineOf(starts, c.pos), el = lineOf(starts, Math.max(c.pos, c.end - 1));
    if (c.kind === 'line' || c.kind === 'doc' || c.kind === 'tsdoc') {
      const before = text.slice(starts[sl], c.pos);
      if (!/^\s*$/.test(before)) { current = null; continue; } // 코드 뒤 주석
      if (current && current.kind === c.kind && current.el === sl - 1) { current.el = sl; current.items.push(c); continue; }
      current = { kind: c.kind, sl, el: sl, items: [c] };
      groups.push(current);
      continue;
    }
    current = null;
    if (el > sl) groups.push({ kind: c.kind, sl, el, items: [c] });
  }
  // 2) 덩어리마다 지울 줄 고르기
  for (const g of groups) {
    const raw = text.slice(g.items[0].pos, g.items[g.items.length - 1].end);
    if (DIRECTIVE.test(raw)) { kept++; continue; }
    if (baselineText !== undefined && baselineText.includes(norm(raw)) && norm(raw)) { kept++; continue; }
    const lines = [];
    for (let k = g.sl; k <= g.el; k++) {
      const t = lineText(text, starts, k);
      const c = contentOf(t);
      // 문서 주석은 XML 태그를 뺀 글자가 내용이다. 태그가 든 줄은 XML 구조 때문에 항상 남긴다.
      let words = g.kind === 'doc' ? c.replace(/<[^>]*>/g, '').trim() : c;
      if (/^[=\-─━_*#~·.]+$/.test(words)) words = ''; // 구분선은 내용으로 세지 않는다
      const pinned = (g.kind === 'doc' && /</.test(c)) || ((g.kind === 'block' || g.kind === 'xml') && (k === g.sl || k === g.el));
      lines.push({ k, words, pinned });
    }
    const content = lines.filter((l) => l.words);
    if (content.length <= max) continue;
    // 남길 줄 고르기: 기능 설명 줄을 앞에서부터 max개. 정책 번호 줄(POL-xx : 이름)·입출력 줄(- in / - out)은
    // 다른 설명이 없을 때만 남긴다. 구조상 남는 줄(블록 여닫는 줄·문서 주석 태그 줄)의 설명도 max에 센다.
    const minor = (w) => (/^POL-\d+(-\d+)?\s*:/.test(w) && !/[—.]/.test(w)) || /^-\s*(in|out)\s*:/i.test(w);
    const preferred = content.filter((l) => !minor(l.words));
    const pool = preferred.length ? preferred : content;
    let budget = max - content.filter((l) => l.pinned && pool.includes(l)).length;
    const keep = new Set(lines.filter((l) => l.pinned).map((l) => l.k));
    for (const l of pool) {
      if (keep.has(l.k)) continue;
      if (budget > 0) { keep.add(l.k); budget--; }
    }
    for (const l of content) if (MARKER.test(l.words)) keep.add(l.k);
    const remove = lines.filter((l) => !keep.has(l.k)).map((l) => l.k);
    if (remove.length) { remove.forEach((k) => drop.add(k)); g.removed = remove.length; }
  }
  if (!drop.size) return { text, removed: 0, groups: 0, kept };
  let out = '';
  for (let k = 0; k < starts.length; k++) {
    if (drop.has(k)) continue;
    out += text.slice(starts[k], k + 1 < starts.length ? starts[k + 1] : text.length);
  }
  return { text: out, removed: drop.size, groups: groups.filter((g) => g.removed).length, kept };
}

/* ---------- 비교(검증) ---------- */

function stripRanges(text, ranges) {
  let out = '', last = 0;
  for (const r of ranges) { out += text.slice(last, r.pos); last = r.end; }
  return out + text.slice(last);
}

function codeSignature(file, text, tsPath) {
  const ext = path.extname(file).toLowerCase();
  if (ext === '.ts' || ext === '.tsx') {
    const { ts, sf } = tsSource(file, text, tsPath);
    return tsLeaves(ts, sf).map((t) => {
      const raw = text.slice(t.getStart(sf, false), t.end);
      return `${t.kind}:${t.kind === ts.SyntaxKind.JsxText || t.kind === ts.SyntaxKind.JsxTextAllWhiteSpaces ? raw.replace(/\s+/g, ' ') : raw}`;
    }).join('\u0001');
  }
  return stripRanges(text, findComments(file, text, tsPath)).replace(/\s+/g, '');
}

function isTarget(rel, keep) {
  return TARGET_EXT.has(path.extname(rel).toLowerCase()) && !keep.some((k) => rel.startsWith(k));
}

function main() {
  const opts = parseArgs(process.argv.slice(2));
  const root = path.resolve(opts.root);
  const files = listFiles(root);
  const errors = [];
  if (opts.mode === 'simplify') {
    const report = [`# 주석 간략화 — ${path.basename(root)} (덩어리당 최대 ${opts.max}줄, 표식·지시어 예외)`,
      `# 고치지 않은 경로(--keep): ${opts.keep.join(', ') || '없음'} / 기준 파일 주석 보존(--baseline): ${opts.baseline ? '예' : '아니오'}`,
      '# 형식: 상대 경로<TAB>줄인 덩어리 수<TAB>지운 줄 수'];
    let total = 0, totalGroups = 0, changed = 0, targets = 0;
    for (const rel of files) {
      if (!isTarget(rel, opts.keep)) continue;
      targets++;
      const file = path.join(root, rel);
      try {
        const { bom, text } = readText(file);
        let baselineText;
        if (opts.baseline) {
          const bf = path.join(opts.baseline, rel);
          if (fs.existsSync(bf)) baselineText = readText(bf).text.replace(/\s+/g, ' ');
        }
        const r = simplifyText(text, findComments(rel, text, opts.ts), opts.max, baselineText);
        if (r.removed) {
          if (codeSignature(rel, text, opts.ts) !== codeSignature(rel, r.text, opts.ts)) throw new Error('간략화 뒤 코드가 달라짐');
          writeText(file, bom, r.text);
          report.push(`${rel}\t${r.groups}\t${r.removed}`);
          total += r.removed; totalGroups += r.groups; changed++;
        }
      } catch (e) { errors.push(`${rel}: ${e.message}`); }
    }
    report.push(`# 합계: 대상 ${targets}개 중 ${changed}개 파일, 덩어리 ${totalGroups}개, 지운 줄 ${total}줄`);
    if (opts.report) fs.writeFileSync(opts.report, '﻿' + report.join('\r\n') + '\r\n');
    console.log(`[comments] ${path.basename(root)}: 대상 ${targets} / 변경 ${changed} 파일 / 덩어리 ${totalGroups} / ${total}줄 삭제`);
  } else {
    const orig = path.resolve(opts.orig);
    const origFiles = listFiles(orig);
    if (origFiles.join('\n') !== files.join('\n')) errors.push('파일 목록이 원본 사본과 다름');
    let compared = 0;
    for (const rel of files) {
      const a = path.join(orig, rel), b = path.join(root, rel);
      if (!fs.existsSync(a)) continue;
      const ext = path.extname(rel).toLowerCase();
      try {
        if (!TARGET_EXT.has(ext)) {
          if (!fs.readFileSync(a).equals(fs.readFileSync(b))) errors.push(`${rel}: 대상이 아닌 파일이 바뀜`);
          continue;
        }
        const ra = readText(a), rb = readText(b);
        if (ra.bom !== rb.bom) errors.push(`${rel}: BOM이 바뀜`);
        if (/\r\n/.test(ra.text) !== /\r\n/.test(rb.text)) errors.push(`${rel}: 줄바꿈 형식이 바뀜`);
        if (codeSignature(rel, ra.text, opts.ts) !== codeSignature(rel, rb.text, opts.ts)) errors.push(`${rel}: 주석을 뺀 코드가 다름`);
        compared++;
      } catch (e) { errors.push(`${rel}: ${e.message}`); }
    }
    console.log(`[comments verify] ${path.basename(root)}: 파일 ${files.length}개, 코드 비교 ${compared}개, 불일치 ${errors.length}`);
  }
  if (errors.length) {
    for (const e of errors) console.error(`  오류: ${e}`);
    process.exit(1);
  }
}

main();
