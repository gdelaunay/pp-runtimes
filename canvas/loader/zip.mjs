// Lecture d'une entrée d'archive zip (.msapr), sans dépendance : répertoire central, puis inflate
import { readFileSync } from 'node:fs';
import { inflateRawSync } from 'node:zlib';

const normalize = (path) => path.replace(/\\/g, '/').toLowerCase();

function entries(buf, file) {
  let end = buf.length - 22;
  while (end >= Math.max(0, buf.length - 65557) && buf.readUInt32LE(end) !== 0x06054b50) end--;
  if (end < 0 || buf.readUInt32LE(end) !== 0x06054b50) throw new Error(`${file} : archive zip illisible`);
  const count = buf.readUInt16LE(end + 10);
  let pos = buf.readUInt32LE(end + 16);
  const list = [];
  for (let i = 0; i < count; i++) {
    const nameLength = buf.readUInt16LE(pos + 28);
    list.push({
      name: buf.toString('utf8', pos + 46, pos + 46 + nameLength),
      method: buf.readUInt16LE(pos + 10),
      size: buf.readUInt32LE(pos + 20),
      local: buf.readUInt32LE(pos + 42),
    });
    pos += 46 + nameLength + buf.readUInt16LE(pos + 30) + buf.readUInt16LE(pos + 32);
  }
  return list;
}

// Contenu de la première entrée dont le chemin (séparateurs / ou \) se termine par suffix, undefined sinon
export function readZipEntry(file, suffix) {
  const buf = readFileSync(file);
  const entry = entries(buf, file).find((e) => normalize(e.name).endsWith(normalize(suffix)));
  if (!entry) return undefined;
  const start = entry.local + 30 + buf.readUInt16LE(entry.local + 26) + buf.readUInt16LE(entry.local + 28);
  const data = buf.subarray(start, start + entry.size);
  return entry.method === 0 ? data : inflateRawSync(data);
}
