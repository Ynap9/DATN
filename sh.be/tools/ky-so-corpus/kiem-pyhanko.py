"""Kiểm chéo bằng pyHanko các file do ky-so-corpus ký: chữ ký cuối phải nguyên vẹn, hợp lệ, phủ toàn bộ file.

Dùng: python kiem-pyhanko.py <thư mục kết quả của ky-so-corpus> [thư mục chứa CA gốc .crt]
Cần: pip install pyhanko pyhanko-certvalidator
"""
import glob
import os
import sys

from pyhanko.keys import load_cert_from_pemder
from pyhanko.pdf_utils.reader import PdfFileReader
from pyhanko.sign.validation import validate_pdf_signature
from pyhanko.sign.validation.status import SignatureCoverageLevel
from pyhanko_certvalidator import ValidationContext


output_directory = sys.argv[1]
root_directory = sys.argv[2] if len(sys.argv) > 2 else None
trust_roots = [load_cert_from_pemder(os.path.join(output_directory, 'signer.cer'))]
if root_directory:
    trust_roots += [load_cert_from_pemder(p) for p in glob.glob(os.path.join(root_directory, '*.crt'))]

passed, failed = 0, []
for path in sorted(glob.glob(os.path.join(output_directory, '*.pdf'))):
    try:
        with open(path, 'rb') as stream:
            reader = PdfFileReader(stream, strict=False)
            signature = reader.embedded_signatures[-1]
            status = validate_pdf_signature(signature, ValidationContext(trust_roots=trust_roots, allow_fetching=False, revocation_mode='soft-fail'))
            ok = status.intact and status.valid and status.coverage == SignatureCoverageLevel.ENTIRE_FILE and status.trusted
            if ok:
                passed += 1
            else:
                failed.append((os.path.basename(path), f'intact={status.intact} valid={status.valid} trusted={status.trusted} coverage={status.coverage}'))
    except Exception as ex:
        failed.append((os.path.basename(path), f'{type(ex).__name__}: {ex}'))

print(f'pyHanko: {passed} đạt, {len(failed)} lỗi')
for name, reason in failed:
    print(f'  {name}: {reason}')
