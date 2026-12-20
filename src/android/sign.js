// Signs an APK (signature scheme v2, Android 7 or later). Usage: node sign.js unsigned.apk signed.apk key.pem cert.pem
const fs = require('fs'), crypto = require('crypto'), [, , src, out, keyFile, certFile] = process.argv;
const u32 = n => { const b = Buffer.alloc(4); b.writeUInt32LE(n); return b; }, sized = (...x) => { const b = Buffer.concat(x); return Buffer.concat([u32(b.length), b]); };
const sha = (...x) => { const h = crypto.createHash('sha256'); x.forEach(y => h.update(y)); return h.digest(); };
const key = crypto.createPrivateKey(fs.readFileSync(keyFile)), cert = new crypto.X509Certificate(fs.readFileSync(certFile));
const pub = crypto.createPublicKey(key).export({ type: 'spki', format: 'der' }), ALG = u32(0x0103); // RSA PKCS1 v1.5 with SHA-256
const apk = fs.readFileSync(src); let e = apk.length - 22; while (apk.readUInt32LE(e) !== 0x06054b50) e--;
const cd = apk.readUInt32LE(e + 16), parts = [apk.subarray(0, cd), apk.subarray(cd, e), apk.subarray(e)]; // the end record already points at cd, where the signature goes
const MB = 1 << 20, chunks = []; for (const p of parts) for (let i = 0; i < p.length; i += MB) { const c = p.subarray(i, i + MB); chunks.push(sha(Buffer.from([0xa5]), u32(c.length), c)); }
const digest = sha(Buffer.from([0x5a]), u32(chunks.length), ...chunks);
const signed = Buffer.concat([sized(sized(ALG, sized(digest))), sized(sized(cert.raw)), sized()]);
const signer = sized(sized(signed), sized(sized(ALG, sized(crypto.sign('sha256', signed, key)))), sized(pub)), value = sized(signer);
const u64 = n => { const b = Buffer.alloc(8); b.writeBigUInt64LE(BigInt(n)); return b; };
const pair = Buffer.concat([u64(value.length + 4), u32(0x7109871a), value]), size = pair.length + 24;
const block = Buffer.concat([u64(size), pair, u64(size), Buffer.from('APK Sig Block 42')]), end = Buffer.from(parts[2]); end.writeUInt32LE(cd + block.length, 16);
fs.writeFileSync(out, Buffer.concat([parts[0], block, parts[1], end])); console.log('signed, certificate', cert.fingerprint256);
