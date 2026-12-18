#!/usr/bin/env python3
"""Decrypt an encrypted Aegis Authenticator vault JSON export."""

import argparse
import base64
import getpass
import json
import sys

import cryptography.exceptions
from cryptography.hazmat.backends import default_backend
from cryptography.hazmat.primitives.ciphers.aead import AESGCM
from cryptography.hazmat.primitives.kdf.scrypt import Scrypt


def decrypt_vault(input_path, password_bytes):
    """Decrypt an Aegis encrypted JSON vault and return the formatted JSON string."""
    with open(input_path, "r", encoding="utf-8") as f:
        data = json.load(f)

    header = data.get("header")
    if not header or not header.get("slots"):
        raise ValueError("Format brankas tidak valid atau file tidak terenkripsi.")

    slots = [slot for slot in header["slots"] if slot.get("type") == 1]
    if not slots:
        raise ValueError("Tidak ada password slot (type 1) ditemukan di brankas.")

    backend = default_backend()
    master_key = None

    for slot in slots:
        kdf = Scrypt(
            salt=bytes.fromhex(slot["salt"]),
            length=32,
            n=slot["n"],
            r=slot["r"],
            p=slot["p"],
            backend=backend,
        )
        key = kdf.derive(password_bytes)
        cipher = AESGCM(key)
        params = slot["key_params"]
        try:
            master_key = cipher.decrypt(
                nonce=bytes.fromhex(params["nonce"]),
                data=bytes.fromhex(slot["key"]) + bytes.fromhex(params["tag"]),
                associated_data=None,
            )
            break
        except cryptography.exceptions.InvalidTag:
            continue

    if master_key is None:
        raise ValueError("Password salah atau gagal mendekripsi master key.")

    content = base64.b64decode(data["db"])
    db_params = header["params"]
    db_bytes = AESGCM(master_key).decrypt(
        nonce=bytes.fromhex(db_params["nonce"]),
        data=content + bytes.fromhex(db_params["tag"]),
        associated_data=None,
    )

    parsed_db = json.loads(db_bytes.decode("utf-8"))
    return json.dumps(parsed_db, indent=2, ensure_ascii=False)


def main():
    """Parse CLI arguments, prompt password, and output decrypted vault JSON."""
    parser = argparse.ArgumentParser(description="Decrypt Aegis encrypted vault JSON")
    parser.add_argument("--input", required=True, help="Path ke file JSON terenkripsi Aegis")
    parser.add_argument("--output", default="-", help="Path output file (default: stdout)")
    args = parser.parse_args()

    password = getpass.getpass("Password Aegis: ").encode("utf-8")

    try:
        result = decrypt_vault(args.input, password)
    except Exception as exc:
        print("Error: " + str(exc), file=sys.stderr)
        sys.exit(1)

    if args.output == "-":
        print(result)
    else:
        with open(args.output, "w", encoding="utf-8") as f:
            f.write(result)
        print("Berhasil didekripsi ke: " + args.output)


if __name__ == "__main__":
    main()
