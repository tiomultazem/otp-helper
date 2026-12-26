#!/usr/bin/env python3
"""Decrypt an encrypted Aegis Authenticator vault JSON export."""

import argparse
import base64
import getpass
import json
import sys
from urllib.parse import quote

import cryptography.exceptions
from cryptography.hazmat.backends import default_backend
from cryptography.hazmat.primitives.ciphers.aead import AESGCM
from cryptography.hazmat.primitives.kdf.scrypt import Scrypt


def decrypt_vault_dict(input_path, password_bytes):
    """Decrypt an Aegis vault JSON file and return the parsed db dictionary."""
    with open(input_path, "r", encoding="utf-8") as f:
        data = json.load(f)

    if isinstance(data.get("db"), dict):
        return data["db"]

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

    return json.loads(db_bytes.decode("utf-8"))


def decrypt_vault(input_path, password_bytes):
    """Decrypt an Aegis encrypted JSON vault and return the formatted JSON string."""
    parsed_db = decrypt_vault_dict(input_path, password_bytes)
    return json.dumps(parsed_db, indent=2, ensure_ascii=False)


def entry_to_otpauth_uri(entry):
    """Convert one Aegis vault entry into a standard otpauth:// URI or a skip warning."""
    entry_type = str(entry.get("type") or "totp").strip().lower()
    name = str(entry.get("name") or "").strip()
    issuer = str(entry.get("issuer") or "").strip()
    info = entry.get("info") or {}
    secret = str(info.get("secret") or "").strip()

    if not secret:
        return None, f"[SKIP] {issuer} | {name} (secret kosong)"
    if entry_type not in ("totp", "hotp"):
        return None, f"[SKIP] {issuer} | {name} (tipe '{entry_type}' tidak kompatibel dengan otpauth:// standar)"

    if issuer and name:
        label = f"{quote(issuer, safe='')}:{quote(name, safe='')}"
    elif name:
        label = quote(name, safe="")
    elif issuer:
        label = quote(issuer, safe="")
    else:
        label = "Account"

    algo = str(info.get("algo") or "SHA1").strip().upper()
    digits = info.get("digits") if info.get("digits") is not None else 6

    params = [("secret", secret)]
    if issuer:
        params.append(("issuer", issuer))
    params.append(("algorithm", algo))
    params.append(("digits", str(digits)))

    if entry_type == "totp":
        period = info.get("period") if info.get("period") is not None else 30
        params.append(("period", str(period)))
    else:
        counter = info.get("counter") if info.get("counter") is not None else 0
        params.append(("counter", str(counter)))

    query = "&".join(f"{k}={quote(v, safe='')}" for k, v in params)
    return f"otpauth://{entry_type}/{label}?{query}", None


def format_otpauth_uris(parsed_db):
    """Format all compatible vault entries as newline-separated otpauth:// URIs."""
    uris = []
    warnings = []
    for entry in parsed_db.get("entries", []):
        uri, warning = entry_to_otpauth_uri(entry)
        if uri:
            uris.append(uri)
        if warning:
            warnings.append(warning)
    return "\n".join(uris), warnings


def main():
    """Parse CLI arguments, prompt password, and output otpauth:// URIs or JSON."""
    parser = argparse.ArgumentParser(description="Decrypt Aegis encrypted vault JSON")
    parser.add_argument("--input", required=True, help="Path ke file JSON terenkripsi Aegis")
    parser.add_argument("--output", default="-", help="Path output file (default: stdout)")
    parser.add_argument("--format", choices=["uri", "json"], default="uri", help="Format output (default: uri)")
    args = parser.parse_args()

    password = getpass.getpass("Password Aegis: ").encode("utf-8")

    try:
        parsed_db = decrypt_vault_dict(args.input, password)
    except Exception as exc:
        print("Error: " + str(exc), file=sys.stderr)
        sys.exit(1)

    if args.format == "json":
        result = json.dumps(parsed_db, indent=2, ensure_ascii=False)
        warnings = []
    else:
        result, warnings = format_otpauth_uris(parsed_db)

    for warning in warnings:
        print(warning, file=sys.stderr)

    if args.output == "-":
        print(result)
    else:
        with open(args.output, "w", encoding="utf-8") as f:
            f.write(result)
        print("Berhasil didekripsi ke: " + args.output)


if __name__ == "__main__":
    main()
