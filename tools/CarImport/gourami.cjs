// Converts the downloaded "Gourami - Luxury Saloon" glTF (CC BY 4.0, Fishboe)
// into the car file of the game: fits it to the wheels of the soft body frame,
// takes one wheel out, sorts the windows and adds a plain cabin.
//   node gourami.cjs <folder with scene.gltf> <Gourami.bytes>
"use strict";
const fs = require("fs"), [, , D, OUT] = process.argv;
const g = JSON.parse(fs.readFileSync(D + "/scene.gltf", "utf8")), bin = fs.readFileSync(D + "/scene.bin");
const read = i => {
  const a = g.accessors[i], b = g.bufferViews[a.bufferView], n = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 }[a.type];
  const size = { 5126: 4, 5125: 4, 5123: 2 }[a.componentType], step = b.byteStride || n * size, o = (b.byteOffset || 0) + (a.byteOffset || 0), r = [];
  for (let k = 0; k < a.count; k++) for (let j = 0; j < n; j++) {
    const p = o + k * step + j * size;
    r.push(a.componentType == 5126 ? bin.readFloatLE(p) : a.componentType == 5125 ? bin.readUInt32LE(p) : bin.readUInt16LE(p));
  }
  return r;
};
const mul = (a, b) => { const r = Array(16).fill(0); for (let c = 0; c < 4; c++) for (let w = 0; w < 4; w++) for (let k = 0; k < 4; k++) r[c * 4 + w] += a[k * 4 + w] * b[c * 4 + k]; return r; };
const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const unit = a => { const l = Math.hypot(...a) || 1; return a.map(x => x / l); }, mix = (a, b, t) => a.map((x, i) => x + (b[i] - x) * t);

// Source triangles by material as corners {p,n,t}, front turned to +Z.
const source = {};
(function walk(i, M) {
  const n = g.nodes[i]; if (n.matrix) M = mul(M, n.matrix);
  if (n.mesh !== undefined) for (const p of g.meshes[n.mesh].primitives) {
    const v = read(p.attributes.POSITION), q = read(p.attributes.NORMAL), uv = p.attributes.TEXCOORD_0 !== undefined ? read(p.attributes.TEXCOORD_0) : null, t = read(p.indices), at = [];
    for (let k = 0; k * 3 < v.length; k++) {
      const P = [0, 1, 2].map(r => M[r] * v[3 * k] + M[4 + r] * v[3 * k + 1] + M[8 + r] * v[3 * k + 2] + M[12 + r]);
      const N = unit([0, 1, 2].map(r => M[r] * q[3 * k] + M[4 + r] * q[3 * k + 1] + M[8 + r] * q[3 * k + 2]));
      at.push({ p: [P[0], P[1], -P[2]], n: [N[0], N[1], -N[2]], t: uv ? [uv[2 * k], 1 - uv[2 * k + 1]] : [0, 0] });
    }
    const list = source[g.materials[p.material].name] = source[g.materials[p.material].name] || [];
    for (let k = 0; k < t.length; k += 3) list.push([at[t[k]], at[t[k + 1]], at[t[k + 2]]]);
  }
  for (const c of n.children || []) walk(c, M);
})(g.scenes[0].nodes[0], [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);

// Connected pieces of a triangle list.
const pieces = list => {
  const id = new Map(), par = [], find = x => { while (par[x] != x) x = par[x] = par[par[x]]; return x; };
  const key = c => { const s = c.p.map(x => Math.round(x * 2e4)).join(); if (!id.has(s)) { id.set(s, par.length); par.push(par.length); } return id.get(s); };
  const k = list.map(t => t.map(key)); for (const [a, b, c] of k) { par[find(b)] = find(a); par[find(c)] = find(a); }
  const m = new Map(); list.forEach((t, i) => { const r = find(k[i][0]); if (!m.has(r)) m.set(r, []); m.get(r).push(t); });
  return [...m.values()];
};
const bounds = list => { const lo = [9, 9, 9], hi = [-9, -9, -9]; for (const t of list) for (const c of t) for (let q = 0; q < 3; q++) { lo[q] = Math.min(lo[q], c.p[q]); hi[q] = Math.max(hi[q], c.p[q]); } return { lo, hi }; };

// Source: axles 1.56 ahead and 1.54 behind, wheels .36 in radius standing at
// -.26. The frame: axles at 1.65, wheels .33.
const S = .93, FA = 1.56, RA = 1.54, Y0 = -.26, HUB = .10, ARCH = .40, AXLE = 1.65, NOSE = .70, TAIL = .82;
const NOSE0 = (2.52 - FA) * S, TAIL0 = (2.88 - RA) * S;
const fitZ = z => {
  const front = z > 0, axle = front ? FA : RA, a = Math.abs(z), d = (a - axle) * S; let q;
  if (d < -ARCH) q = (AXLE - ARCH) * a / (axle - ARCH / S);
  else {
    const from = .38, L = (front ? NOSE0 : TAIL0) - from, T = (front ? NOSE : TAIL) - from;
    // Past the arch the overhang is shortened, most at the end.
    q = AXLE + (d <= from ? d : from + (d - from) / (1 + (d - from) * (1 / T - 1 / L)));
  }
  return front ? q : -q;
};
const fit = c => {
  const h = 1e-3, slope = (fitZ(c.p[2] + h) - fitZ(c.p[2] - h)) / (2 * h);
  return { p: [c.p[0] * S, (c.p[1] - Y0) * S, fitZ(c.p[2])], n: unit([c.n[0] / S, c.n[1] / S, c.n[2] / Math.max(slope, .05)]), t: c.t };
};

// Triangles with an edge over `limit` are split; neighbours split the same way.
const split = (list, limit) => {
  const half = (a, b) => ({ p: mix(a.p, b.p, .5), n: unit(mix(a.n, b.n, .5)), t: mix(a.t, b.t, .5) }), out = [];
  const go = (t, deep) => {
    const len = [0, 1, 2].map(i => Math.hypot(...sub(t[i].p, t[(i + 1) % 3].p))), i = len.indexOf(Math.max(...len));
    if (len[i] <= limit || deep > 14) { out.push(t); return; }
    const m = half(t[i], t[(i + 1) % 3]), o = t[(i + 2) % 3]; go([t[i], m, o], deep + 1); go([m, t[(i + 1) % 3], o], deep + 1);
  };
  for (const t of list) { const from = out.length; go(t, 0); if (t.panel !== undefined) for (let i = from; i < out.length; i++) out[i].panel = t.panel; } return out;
};

// The panels that open: the paint folds sharply only at their gaps, so faces
// joined by gentle edges are one panel. Triangles carry the number, none for the body.
const Panel = { Bonnet: 0, Boot: 1, FrontLeft: 2, FrontRight: 3, RearLeft: 4, RearRight: 5 }, panelCount = 6;
const place = c => c.p.map(x => Math.round(x * 2e4)).join(), faceOf = t => { const k = unit(cross(sub(t[1].p, t[0].p), sub(t[2].p, t[0].p))); return dot(k, t[0].n) < 0 ? k.map(x => -x) : k; };
const outerEdges = [];
{
  const shell = pieces(source.Paint).sort((a, b) => b.length - a.length)[0], face = shell.map(faceOf), edges = new Map();
  shell.forEach((t, i) => { for (let e = 0; e < 3; e++) { const k = [place(t[e]), place(t[(e + 1) % 3])].sort().join("|"); if (!edges.has(k)) edges.set(k, []); edges.get(k).push([i, t[e], t[(e + 1) % 3]]); } });
  const par = shell.map((_, i) => i), find = x => { while (par[x] != x) x = par[x] = par[par[x]]; return x; };
  for (const v of edges.values()) if (v.length == 2 && dot(face[v[0][0]], face[v[1][0]]) > Math.cos(50 / 57.3)) par[find(v[1][0])] = find(v[0][0]);
  const regions = new Map(); shell.forEach((t, i) => { const r = find(i); if (!regions.has(r)) regions.set(r, []); regions.get(r).push(t); });
  const found = new Set();
  for (const list of regions.values()) {
    if (list.length < 1000) continue;
    const { lo, hi } = bounds(list.map(t => t.map(fit))), z = (lo[2] + hi[2]) / 2, x = (lo[0] + hi[0]) / 2;
    if (hi[2] - lo[2] > 3) continue;
    const id = Math.abs(x) < .1 ? (z > 0 ? Panel.Bonnet : Panel.Boot) : (z > 0 ? 2 : 4) + (x > 0 ? 1 : 0);
    if (found.has(id)) throw Error("two panels " + id); found.add(id); for (const t of list) t.panel = id;
  }
  if (found.size != panelCount) throw Error("panels found: " + [...found]);
  // Single faces of the gaps left over go with their neighbour.
  for (const list of regions.values()) if (list.length < 1000) {
    const near = {}; for (const t of list) for (let e = 0; e < 3; e++) for (const [i] of edges.get([place(t[e]), place(t[(e + 1) % 3])].sort().join("|"))) if (shell[i].panel !== undefined) near[shell[i].panel] = (near[shell[i].panel] || 0) + 1;
    const best = Object.keys(near).sort((a, b) => near[b] - near[a])[0]; if (best !== undefined) for (const t of list) t.panel = +best;
  }
  for (const v of edges.values()) {
    const p = shell[v[0][0]].panel, q = v.length > 1 ? shell[v[1][0]].panel : p;
    if (v.length > 1 && p !== q) for (const [i, a, b] of v) outerEdges.push({ a, b, panel: shell[i].panel, n: face[i], gap: true });
    else if (v.length == 1 && p !== undefined) { const [i, a, b] = v[0]; outerEdges.push({ a, b, panel: p, n: face[i] }); }
  }
}
// Everything else goes with the paint next to it: small pieces as a whole, long
// trims are cut where they cross a gap.
{
  const cells = new Map(), C = .06, cell = p => p.map(x => Math.floor(x / C));
  for (const t of source.Paint) {
    const m = [t[0].p, t[1].p, t[2].p, mix(t[0].p, mix(t[1].p, t[2].p, .5), 2 / 3), mix(t[0].p, t[1].p, .5), mix(t[1].p, t[2].p, .5), mix(t[2].p, t[0].p, .5)];

    for (const p of m) { const k = cell(p).join(); if (!cells.has(k)) cells.set(k, []); cells.get(k).push([p, t.panel]); }
  }
  const nearest = p => { const c = cell(p); let best = .12, id; for (let r = 1; r <= 2; r++) { for (let x = -r; x <= r; x++) for (let y = -r; y <= r; y++) for (let z = -r; z <= r; z++) for (const [q, i] of cells.get([c[0] + x, c[1] + y, c[2] + z].join()) || []) { const d = Math.hypot(...sub(p, q)); if (d < best) { best = d; id = i; } } if (best < .06) break; } return id; };
  for (const name in source) {
    if (/^(Background|Floor|Tire|SilverWheel|BlackWheel|BrakeDisc|Caliper|Mesh|NumberPlate)/.test(name)) continue;
    const out = [];
    for (const piece of pieces(source[name])) {
      if (piece.some(t => t.panel !== undefined) || name == "Paint" && piece.length > 1000) { out.push(...piece); continue; }
      const { lo, hi } = bounds(piece), long = hi[2] - lo[2] > 1.5 && Math.abs(lo[0] + hi[0]) > .5 && name != "Glass";
      if (!long) {
        const votes = {}; for (const t of piece) for (const c of t) { const id = nearest(c.p); votes[id] = (votes[id] || 0) + 1; }
        let id = Object.keys(votes).sort((a, b) => votes[b] - votes[a])[0];
        const f = bounds(piece.map(t => t.map(fit))), x = (f.lo[0] + f.hi[0]) / 2, z = (f.lo[2] + f.hi[2]) / 2, right = x > 0 ? 1 : 0;
        // Grille, lamps and the wiper cowl stay; only the badge lifts with the bonnet.
        if (id == Panel.Bonnet && (f.lo[1] < .73 || f.hi[2] < 1.4)) id = "undefined";
        // Mirrors, and the side windows with their frames, belong to the doors.
        if (Math.abs(x) > .7 && f.lo[1] > .86 && f.hi[1] < 1.08 && f.lo[2] > .5 && f.hi[2] < .95) id = Panel.FrontLeft + right;
        else if (Math.abs(x) > .55 && f.lo[1] > .88 && f.hi[1] > 1.2) id = (z > -.4 ? Panel.FrontLeft : Panel.RearLeft) + right;
        if (id !== "undefined") for (const t of piece) t.panel = +id;
        out.push(...piece); continue;
      }
      const half = (a, b) => ({ p: mix(a.p, b.p, .5), n: unit(mix(a.n, b.n, .5)), t: mix(a.t, b.t, .5) });
      const go = (t, deep) => {
        const id = t.map(c => nearest(c.p)); if (id[0] === id[1] && id[1] === id[2]) { t.panel = id[0]; out.push(t); return; }
        const len = [0, 1, 2].map(i => Math.hypot(...sub(t[i].p, t[(i + 1) % 3].p))), i = len.indexOf(Math.max(...len));
        if (len[i] < .012 || deep > 14) { t.panel = id[0]; out.push(t); return; }
        const m = half(t[i], t[(i + 1) % 3]), o = t[(i + 2) % 3]; go([t[i], m, o], deep + 1); go([m, t[(i + 1) % 3], o], deep + 1);
      };
      for (const t of piece) go(t, 0);
    }
    source[name] = out;
  }
}
const keep = (t, f) => { const r = t.map(f); r.panel = t.panel; return r; };

const Role = { Plain: 0, Paint: 1, TailLamp: 2, HeadLamp: 3, Indicator: 4, Glass: 5, Cover: 6, Trim: 7 };
// name, colour, metallic, smoothness, role, texture
const look = {
  Paint: [[.43, .43, .43], .55, .84, Role.Paint], Chrome: [[.80, .81, .83], 1, .88], GlossBlack: [[.012, .012, .013], 0, .88],
  MatteBlack: [[.012, .012, .012], 0, .25], Mesh: [[.46, .46, .46], 0, .4, 0, "Gourami.Mesh"], material: [[.85, .87, .9], 0, .8, Role.HeadLamp],
  RearLightInner: [[.30, .008, .006], 0, .85], RearLED: [[.55, .01, .008], 0, .85, Role.TailLamp], IndicatorLED: [[.7, .2, .02], 0, .8, Role.Indicator],
  Logo: [[1, 1, 1], 0, .8, 0, "Gourami.Logo"], NumberPlateF: [[.85, .85, .85], 0, .5, 0, "Gourami.PlateFront"], NumberPlateR: [[.85, .85, .85], 0, .5, 0, "Gourami.PlateRear"],
  Tire: [[.018, .018, .019], 0, .3], SilverWheel: [[.36, .37, .38], .9, .75], BlackWheel: [[.10, .10, .105], .6, .7], BrakeDisc: [[.40, .40, .40], .9, .55], Caliper: [[.55, .01, .008], 0, .8],
  Under: [[.020, .020, .021], .1, .35, Role.Trim], Engine: [[.16, .165, .17], .75, .55, Role.Trim],
  Lining: [[.035, .034, .034], 0, .2, Role.Trim], Seat: [[.16, .085, .045], 0, .45, Role.Trim], Dash: [[.022, .022, .024], 0, .35, Role.Trim], Screen: [[.01, .012, .016], 0, .92, Role.Trim],
  Glass: [[.02, .025, .03], 0, .95, Role.Glass], LightGlass: [[.02, .02, .02], 0, .95, Role.Cover],
};
const body = [], wheel = [], caliper = [];
const group = (to, name, list) => { if (list.length) to.push({ name, list }); };

// One wheel: the front left one, about its axle, outside towards -X.
const WX = .805;
for (const name in source) {
  if (/^(Background|Floor)/.test(name) || name == "Glass") continue;
  const stay = [], turn = [];
  for (const piece of pieces(source[name])) {
    const { lo, hi } = bounds(piece), cz = (lo[2] + hi[2]) / 2, cx = (lo[0] + hi[0]) / 2, front = cz > 0, axle = front ? FA : -RA;
    const r = Math.max(hi[2] - axle, axle - lo[2], hi[1] - HUB, HUB - lo[1]);
    const inside = name == "Tire" || name == "BrakeDisc" || name == "Caliper" || name == "SilverWheel" || name == "BlackWheel" || (r < .355 && Math.abs(cx) > .6 && name != "MatteBlack" && name != "Paint");
    if (!inside) stay.push(...piece); else if (front && cx < 0) turn.push(...piece);
  }
  const hub = turn.map(t => t.map(c => ({ p: [(c.p[0] + WX) * S, (c.p[1] - HUB) * S, (c.p[2] - FA) * S], n: c.n, t: c.t })));
  group(name == "Caliper" ? caliper : wheel, name, hub);
  if (stay.length) group(body, name, split(stay.map(t => keep(t, fit)), name == "LightGlass" ? .15 : .13));
}

// The cabin side of the painted body: the same faces, two centimetres in and turned around.
const paint = body.find(x => x.name == "Paint").list, middle = [0, .75, -.35];
const cabin = t => t.every(c => c.p[2] > -1.75 && c.p[2] < 1.12 && c.p[1] > .30 && Math.abs(c.p[0]) < .93) && t.some(c => c.p[1] > .62 || Math.abs(c.p[2] + .1) < 1.15);
const lining = [];
for (const t of paint) {
  if (!cabin(t) || dot(unit(cross(sub(t[1].p, t[0].p), sub(t[2].p, t[0].p))), t[0].n) == 0) continue;
  // The bonnet and the boot lid get their own inside.
  const m = mix(t[0].p, mix(t[1].p, t[2].p, .5), 2 / 3);
  if (t.panel < 2 || m[1] > .84 && (m[2] > .98 && Math.abs(m[0]) < .8 || m[2] < -1.60)) continue;
  lining.push(keep(t, c => ({ p: c.p.map((x, i) => x - c.n[i] * .022), n: c.n.map(x => -x), t: [0, 0] })));
}
// Coarser than the paint: corners within 3 cm share one place.
const coarser = lining => {
  const cell = new Map(), key = (c, panel) => panel + ":" + c.p.map(x => Math.round(x / .03)).join() + (c.n[0] > .3 ? "r" : c.n[0] < -.3 ? "l" : "m");
  for (const t of lining) for (const c of t) { const k = key(c, t.panel); if (!cell.has(k)) cell.set(k, { p: [0, 0, 0], n: [0, 0, 0], w: 0 }); const q = cell.get(k); q.w++; for (let i = 0; i < 3; i++) { q.p[i] += c.p[i]; q.n[i] += c.n[i]; } }
  for (const q of cell.values()) { q.p = q.p.map(x => x / q.w); q.n = unit(q.n); q.t = [0, 0]; }
  const seen = new Set(), coarse = [];
  for (const t of lining) { const k = t.map(c => key(c, t.panel)); if (k[0] == k[1] || k[1] == k[2] || k[0] == k[2]) continue; const id = [...k].sort().join("|"); if (seen.has(id)) continue; seen.add(id); const r = k.map(x => cell.get(x)); r.panel = t.panel; coarse.push(r); }
  return coarse;
};
group(body, "Lining", coarser(lining));
// The underside of the bonnet and the boot lid, and the folded edges all around
// every opening, on the panel and on the body.
group(body, "Under", coarser(paint.filter(t => t.panel < 2 && Math.abs(faceOf(t)[1]) > .35).map(t => keep(t, c => ({ p: c.p.map((x, i) => x - c.n[i] * .02), n: c.n.map(x => -x), t: [0, 0] })))));
{
  const fold = [];
  for (const { a, b, panel, n, gap } of outerEdges) {
    const A = fit(a), B = fit(b), N = unit(n), deep = panel === undefined ? .05 : .021;
    if (panel === undefined && !gap) continue;
    const C = A.p.map((x, i) => x - N[i] * deep), E = B.p.map((x, i) => x - N[i] * deep), k = unit(cross(sub(B.p, A.p), sub(C, A.p)));
    for (const s of [1, -1]) { const m = k.map(x => x * s), v = p => ({ p, n: m, t: [0, 0] }); for (const t of [[v(A.p), v(B.p), v(E)], [v(A.p), v(E), v(C)]]) { t.panel = panel; fold.push(t); } }
  }
  paint.push(...split(fold, .13));
}

// Plain cabin parts made of boxes with round edges.
const parts = { Lining: [], Seat: [], Dash: [], Screen: [], Under: [], Engine: [] };
const box = (to, centre, size, round, tilt = 0, n = 2, panel) => {
  const from = parts[to].length;
  const h = size.map(x => x / 2), r = Math.min(round, ...h), cs = Math.cos(tilt), sn = Math.sin(tilt);
  const steps = a => { const s = []; const f = h[a] - r; for (let i = 0; i <= n; i++) s.push(-f - r * Math.cos(i / n * Math.PI / 2)); for (let i = n; i >= 0; i--) s.push(f + r * Math.cos(i / n * Math.PI / 2)); return s; };
  const put = q => { // onto the rounded surface
    const core = q.map((x, i) => Math.max(-(h[i] - r), Math.min(h[i] - r, x))), d = unit(sub(q, core)), p = core.map((x, i) => x + d[i] * r);
    const turn = v => [v[0], v[1] * cs - v[2] * sn, v[1] * sn + v[2] * cs], w = turn(p);
    return { p: w.map((x, i) => x + centre[i]), n: turn(d), t: [0, 0] };
  };
  for (let a = 0; a < 3; a++) for (const side of [-1, 1]) {
    const b = (a + 1) % 3, c = (a + 2) % 3, sb = steps(b), sc = steps(c), at = (i, j) => { const q = [0, 0, 0]; q[a] = side * h[a]; q[b] = sb[i]; q[c] = sc[j]; return put(q); };
    for (let i = 0; i + 1 < sb.length; i++) for (let j = 0; j + 1 < sc.length; j++) { const A = at(i, j), B = at(i + 1, j), C = at(i + 1, j + 1), E = at(i, j + 1); parts[to].push([A, B, C], [A, C, E]); }
  }
  if (panel !== undefined) for (let i = from; i < parts[to].length; i++) parts[to][i].panel = panel;
};
const seat = (x, z, wide) => {
  box("Seat", [x, .46, z], [wide, .16, .52], .06, -.10); box("Seat", [x, .76, z - .30], [wide, .60, .15], .06, -.30);
  for (const s of [-1, 1]) { box("Seat", [x + s * (wide / 2 - .03), .49, z], [.09, .19, .50], .04, -.10); box("Seat", [x + s * (wide / 2 - .04), .74, z - .265], [.09, .48, .17], .04, -.30); }
};
for (const x of [-.37, .37]) { seat(x, .16, .50); box("Seat", [x, 1.10, -.265], [.26, .17, .10], .045, -.15); box("Dash", [x, .34, .14], [.40, .12, .50], .03); }
box("Seat", [0, .47, -.84], [1.26, .18, .52], .06, -.08); box("Seat", [0, .76, -1.16], [1.26, .58, .15], .06, -.38);
for (const x of [-.38, .38]) box("Seat", [x, 1.04, -1.31], [.24, .14, .09], .04, -.25);
box("Lining", [0, .275, -.25], [1.52, .05, 2.45], .02); box("Lining", [0, .55, 1.02], [1.46, .55, .06], .02); box("Lining", [0, .60, -1.42], [1.40, .62, .06], .02);
box("Dash", [0, .87, -1.60], [1.18, .03, .46], .012); // shelf under the rear window
box("Dash", [0, .80, .86], [1.44, .16, .34], .06); box("Dash", [0, .66, .80], [1.40, .24, .26], .06, -.2); box("Dash", [-.37, .885, .75], [.40, .07, .20], .03, -.1);
box("Dash", [0, .42, .22], [.24, .26, 1.05], .04); box("Dash", [0, .57, -.10], [.22, .06, .36], .025);
box("Screen", [-.37, .885, .640], [.32, .085, .012], .005, -.25); box("Screen", [.02, .86, .655], [.30, .15, .012], .005, -.2);
for (const s of [-1, 1]) { box("Dash", [s * .76, .60, .15], [.07, .05, .62], .02, 0, 2, s < 0 ? 2 : 3); box("Dash", [s * .74, .60, -.85], [.07, .05, .55], .02, 0, 2, s < 0 ? 4 : 5); }
// Under the bonnet: engine, covers, battery, radiator, and the sides between the wheels.
box("Engine", [0, .56, 1.52], [.42, .34, .74], .05); box("Engine", [0, .745, 1.50], [.34, .05, .62], .02);
for (const s of [-1, 1]) for (let i = 0; i < 3; i++) box("Under", [s * .10, .775, 1.29 + i * .20], [.12, .025, .13], .01);
box("Under", [-.42, .60, 1.28], [.24, .22, .26], .025); box("Under", [.43, .60, 1.74], [.24, .20, .34], .03); box("Engine", [.42, .63, 1.30], [.16, .14, .16], .05);
box("Engine", [.23, .69, 1.86], [.10, .10, .36], .045); box("Under", [0, .53, 2.10], [1.10, .38, .06], .015); box("Under", [0, .735, 2.12], [1.16, .04, .10], .012);
for (const s of [-1, 1]) { box("Under", [s * .60, .60, 1.62], [.04, .36, 1.10], .012); box("Under", [s * .67, .765, 1.62], [.18, .03, 1.10], .01); }
box("Under", [0, .60, 1.07], [1.30, .40, .03], .01);
// The boot: carpet, sides, and the sill under the lid.
box("Lining", [0, .44, -1.92], [1.08, .04, .82], .015); for (const s of [-1, 1]) box("Lining", [s * .56, .64, -1.92], [.04, .42, .82], .012); box("Lining", [0, .54, -2.33], [1.10, .22, .04], .012);
// Steering wheel of the driver on the left.
{
  const at = [-.37, .80, .50], lean = .42, cs = Math.cos(lean), sn = Math.sin(lean), R = .178, r = .0145, N = 28, M = 8;
  const turn = v => [v[0], v[1] * cs - v[2] * sn, v[1] * sn + v[2] * cs], ring = (i, j) => { const a = i / N * 2 * Math.PI, b = j / M * 2 * Math.PI, d = [Math.cos(a) * Math.cos(b), Math.sin(a) * Math.cos(b), Math.sin(b)]; const p = turn([Math.cos(a) * R + d[0] * r, Math.sin(a) * R + d[1] * r, d[2] * r]); return { p: p.map((x, k) => x + at[k]), n: turn(d), t: [0, 0] }; };
  for (let i = 0; i < N; i++) for (let j = 0; j < M; j++) parts.Dash.push([ring(i, j), ring(i + 1, j), ring(i + 1, j + 1)], [ring(i, j), ring(i + 1, j + 1), ring(i, j + 1)]);
  box("Dash", at, [.11, .10, .05], .02, lean); box("Dash", at, [.34, .032, .014], .006, lean); box("Dash", [at[0], at[1] - .08 * cs, at[2] - .08 * sn], [.032, .15, .014], .006, lean);
  box("Dash", [at[0], at[1] - .04, at[2] + .13], [.05, .05, .26], .02, .4);
}
// Closes the underside between the wheels.
box("Lining", [0, .27, 1.62], [.96, .04, 1.18], .015); box("Lining", [0, .27, -1.88], [.96, .04, .98], .015);
for (const name in parts) { const old = body.find(x => x.name == name), list = split(parts[name], .30); if (old) old.list.push(...list); else group(body, name, list); }

// Windows, front to back: windscreen, roof, rear window, then the sides.
// Texture coordinates are metres along and up the pane.
const panes = pieces(source.Glass).map(list => ({ list: split(list.map(t => keep(t, fit)), .09), ...bounds(list) })).filter(x => x.list.length > 6);
const windows = [];
for (const pane of panes) {
  const b = bounds(pane.list), c = b.lo.map((x, i) => (x + b.hi[i]) / 2); let n = [0, 0, 0];
  for (const t of pane.list) { const k = cross(sub(t[1].p, t[0].p), sub(t[2].p, t[0].p)), s = Math.sign(dot(k, t[0].n)) || 1; n = n.map((x, i) => x + k[i] * s); }
  n = unit(n); if (dot(n, sub(c, middle)) < 0) n = n.map(x => -x);
  // Seen from outside: right to the viewer's right, up as high as it goes.
  const side = Math.abs(n[0]) > .6; let up = side ? [0, 1, 0] : n[2] >= 0 ? [0, 1, -1] : [0, 1, 1]; up = unit(sub(up, n.map(x => x * dot(up, n)))); const right = unit(cross(n, up));
  const lo = [9, 9], hi = [-9, -9], at = p => [dot(sub(p, c), right), dot(sub(p, c), up)];
  for (const t of pane.list) for (const q of t) { q.t = at(q.p); for (let k = 0; k < 2; k++) { lo[k] = Math.min(lo[k], q.t[k]); hi[k] = Math.max(hi[k], q.t[k]); } }
  const corner = (u, v) => { let best = -1e9, p; for (const t of pane.list) for (const q of t) { const s = u * (q.t[0] - (lo[0] + hi[0]) / 2) / (hi[0] - lo[0]) + v * (q.t[1] - (lo[1] + hi[1]) / 2) / (hi[1] - lo[1]); if (s > best) { best = s; p = q; } } return p; };
  const four = [corner(-1, -1), corner(1, -1), corner(1, 1), corner(-1, 1)];
  windows.push({ list: pane.list, c, side, laminated: !side && n[2] > .2 && c[2] > 0, corners: four.map(q => q.p), marks: four.map(q => q.t) });
}
windows.sort((a, b) => a.side - b.side || (a.side ? a.c[0] - b.c[0] : 0) || b.c[2] - a.c[2]);

// File: little endian. Positions are 1/20000 m, normals 1/127, coordinates float.
const chunks = [], w8 = x => chunks.push(Buffer.from([x & 255])), w32 = x => { const b = Buffer.alloc(4); b.writeInt32LE(x); chunks.push(b); }, wf = x => { const b = Buffer.alloc(4); b.writeFloatLE(x); chunks.push(b); };
const text = s => { const b = Buffer.from(s); w8(b.length); chunks.push(b); };
let report = [];
const mesh = (title, groups) => {
  const at = new Map(), v = []; w32(groups.length); const idx = [];
  for (const { name, list, pane } of groups) {
    const index = [];
    for (const t of list) {
      const k = cross(sub(t[1].p, t[0].p), sub(t[2].p, t[0].p)); if (Math.hypot(...k) < 1e-9) continue;
      const s = dot(k, t[0].n) + dot(k, t[1].n) + dot(k, t[2].n), order = s >= 0 ? t : [t[0], t[2], t[1]];
      for (const c of order) {
        const q = [...c.p.map(x => Math.round(x * 20000)), ...c.n.map(x => Math.round(x * 127)), ...c.t.map(x => Math.round(x * 1e4) / 1e4), pane === undefined ? 255 : pane, t.panel === undefined ? 255 : t.panel];
        const key = q.join(); if (!at.has(key)) { at.set(key, v.length); v.push(q); } index.push(at.get(key));
      }
    }
    const [color, metallic, smooth, role = 0, texture = ""] = look[name]; text(name); color.forEach(wf); wf(metallic); wf(smooth); w8(role); text(texture); w32(index.length); idx.push(index);
    report.push(`${title}.${name}${pane === undefined ? "" : pane} ${index.length / 3}`);
  }
  w32(v.length); const b = Buffer.alloc(v.length * 18);
  v.forEach((q, i) => { for (let k = 0; k < 3; k++) { if (Math.abs(q[k]) > 65535) throw Error("range"); b.writeIntLE(q[k], i * 18 + k * 3 - 0, 3); } for (let k = 0; k < 3; k++) b.writeInt8(q[3 + k], i * 18 + 9 + k); b.writeInt16LE(Math.max(-32767, Math.min(32767, Math.round(q[6] * 2500))), i * 18 + 12); b.writeInt16LE(Math.max(-32767, Math.min(32767, Math.round(q[7] * 2500))), i * 18 + 14); b[i * 18 + 16] = q[8]; b[i * 18 + 17] = q[9]; });
  chunks.push(b); for (const index of idx) { const c = Buffer.alloc(index.length * 4); index.forEach((x, i) => c.writeInt32LE(x, i * 4)); chunks.push(c); }
  report.push(`${title}: ${v.length} vertices, ${idx.reduce((s, x) => s + x.length / 3, 0)} triangles`);
};
chunks.push(Buffer.from("VLCAR2")); text("Gourami");
mesh("body", body.filter(x => look[x.name][3] != Role.Cover));
mesh("glass", [...windows.map((x, i) => ({ name: "Glass", list: x.list, pane: i })), ...body.filter(x => look[x.name][3] == Role.Cover)]);
mesh("wheel", wheel); mesh("caliper", caliper);
w32(windows.length); for (const x of windows) { w8(x.laminated ? 1 : 0); x.corners.forEach(p => p.forEach(wf)); x.marks.forEach(p => p.forEach(wf)); }
// Hinges (lower or left first), latch, way it opens, furthest angle, mass.
w32(panelCount);
for (let id = 0; id < panelCount; id++) {
  const skin = paint.filter(t => t.panel == id && t[0].n !== t[1].n).flat().map(c => c.p), { lo, hi } = bounds([skin.map(p => ({ p }))]);
  const near = (...p) => { let best = 9, r; for (const q of skin) { const d = Math.hypot(...sub(q, p)); if (d < best) { best = d; r = q; } } return r; }, s = id % 2 ? 1 : -1;
  const [a, b, latch, way, most, mass] = id == 0 ? [near(-.62, .92, lo[2]), near(.62, .92, lo[2]), near(0, .75, hi[2]), [0, 1, 0], .95, 22] :
    id == 1 ? [near(-.5, 1, hi[2]), near(.5, 1, hi[2]), near(0, .7, lo[2]), [0, 1, 0], 1.25, 20] :
    [near(s * .87, .42, hi[2]), near(s * .87, .82, hi[2]), near(s * .87, .80, lo[2]), [s, 0, 0], 1.15, id < 4 ? 38 : 33];
  for (const p of [a, b, latch, way]) p.forEach(wf); wf(most); wf(mass / 10);
  console.log("panel", id, [a, b, latch].map(p => p.map(x => x.toFixed(2)).join()).join("  "), "skin", lo.map(x => x.toFixed(2)).join(), hi.map(x => x.toFixed(2)).join());
}
const file = Buffer.concat(chunks); fs.writeFileSync(OUT, file);
console.log(report.join("\n")); console.log("windows", windows.map(x => (x.laminated ? "L" : x.side ? "s" : "t") + x.c.map(q => q.toFixed(2))).join(" | "), "bytes", file.length);
if (process.argv[4]) fs.writeFileSync(process.argv[4], JSON.stringify({ body, windows: windows.map(x => x.list), wheel, caliper, look }));
