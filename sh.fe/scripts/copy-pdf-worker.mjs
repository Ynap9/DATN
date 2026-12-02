import { copyFileSync, mkdirSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

// pdf.js phát worker đuôi .mjs, nhiều máy chủ tĩnh trả đuôi đó với application/octet-stream nên trình duyệt từ chối
// chạy module script. Chép sang đuôi .js để không phụ thuộc bảng MIME của từng nơi triển khai.
// Đích nằm trong projects/shared/assets vì đó là thư mục assets duy nhất bản build admin chép ra.
const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const source = resolve(root, 'node_modules/pdfjs-dist/build/pdf.worker.min.mjs');
const target = resolve(root, 'projects/shared/assets/pdf.worker.min.js');

mkdirSync(dirname(target), { recursive: true });
copyFileSync(source, target);
