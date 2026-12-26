// The edges of the openings are folded 5 cm into the body, away from the face they start at. Where that face looks at the
// middle of the car the fold went outwards instead and stood a few millimetres above the wing: pale patches.
// Turns those folds inwards. Run after gourami.cjs:
//   node tools/CarImport/tuck.cjs Assets/VectorLab/Game/Cars/Resources/Gourami.bytes
const fs = require("fs"), F = process.argv[2], b = fs.readFileSync(F); let p = 6;
const str = () => { const n = b[p++], s = b.toString("utf8", p, p + n); p += n; return s; }, i32 = () => { const v = b.readInt32LE(p); p += 4; return v; }; str();
const G = i32(), gs = []; for (let i = 0; i < G; i++) { const name = str(); p += 21; str(); gs.push({ name, n: i32() }); }
const n = i32(), at = p, V = []; for (let i = 0; i < n; i++, p += 18) V.push([0, 3, 6].map(k => b.readIntLE(p + k, 3) / 20000));
const key = i => V[i].map(x => Math.round(x * 20000)).join(), sheets = new Map(), T = [];
for (const g of gs) { for (let t = 0; t < g.n; t += 3) if (g.name == "Paint") { const id = [0, 1, 2].map(k => b.readInt32LE(p + (t + k) * 4)); if (b[at + id[0] * 18 + 17] != 255) continue; const k = id.map(key).sort().join("|"); T.push({ id, k }); sheets.set(k, (sheets.get(k) || 0) + 1); } p += g.n * 4; }
// A fold is drawn from both sides, the skin from one.
const folds = T.filter(t => sheets.get(t.k) > 1), skin = new Set(T.filter(t => sheets.get(t.k) == 1).flatMap(t => t.id.map(key))), from = new Map();
for (const t of folds) for (const i of t.id) if (!skin.has(key(i))) for (const j of t.id) if (skin.has(key(j))) { const d = Math.hypot(...V[i].map((x, k) => x - V[j][k])), o = from.get(key(i)); if (!o || d < o.d) from.set(key(i), { d, p: V[j] }); }
const used = new Set(folds.flatMap(t => t.id)); let moved = 0, lost = 0;
for (const i of used) { if (skin.has(key(i))) continue; const o = from.get(key(i)), s = Math.sign(V[i][0]); if (!o) { lost++; continue; } const out = (V[i][0] - o.p[0]) * s; if (out < .008) continue; moved++;
  const q = [o.p[0] - s * out * .5, Math.min(V[i][1], o.p[1] - .03), V[i][2]]; q.forEach((x, k) => b.writeIntLE(Math.round(x * 20000), at + i * 18 + k * 3, 3)); }
// The rear number plate stood behind the front of its black tray: out by 7 mm, once.
{ p = 6; str(); const g = i32(); let k = -1, first = 0; const all = []; for (let i = 0; i < g; i++) { const name = str(); p += 21; str(); const m = i32(); if (name == "NumberPlateR") k = i; all.push(m); }
  i32(); p += n * 18; for (let i = 0; i < k; i++) p += all[i] * 4; const own = new Set(); for (let i = 0; i < all[k]; i++) own.add(b.readInt32LE(p + i * 4));
  if (Math.min(...[...own].map(i => V[i][2])) > -2.47) for (const i of own) b.writeIntLE(Math.round((V[i][2] - .007) * 20000), at + i * 18 + 6, 3); }
fs.writeFileSync(F, b); console.log(`${folds.length} faces of folds, ${moved} corners turned inwards, ${lost} without a skin beside them`);
