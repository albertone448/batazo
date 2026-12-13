#!/usr/bin/env python3
"""Documentation-as-Code validator for Batazo.

Validates every tracked Markdown file in docs/ (excluding local-only docs/agente/):
  1. YAML frontmatter starts on line 1 with '---' and closes with '---'.
  2. Required frontmatter keys exist: title, slug (lowercase kebab-case), description.
  3. Exactly one top-level H1 ('# ') heading exists outside fenced code blocks.
  4. Every relative Markdown link in docs/ and root README.md resolves on disk.

Exits with code 0 when all checks pass, or 1 if any error is detected.
"""

from __future__ import annotations

import re
import sys
from pathlib import Path
from urllib.parse import unquote

REPO_ROOT = Path(__file__).resolve().parent.parent
DOCS_DIR = REPO_ROOT / "docs"
EXCLUDED_DIRS = {"agente"}

SLUG_RE = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")
LINK_RE = re.compile(r"!?\[[^\]]*\]\(([^)]+)\)")
FENCE_RE = re.compile(r"^\s*(```+|~~~+)")


def iter_doc_files() -> list[Path]:
    files: list[Path] = []
    if not DOCS_DIR.is_dir():
        return files
    for path in sorted(DOCS_DIR.rglob("*.md")):
        rel_parts = path.relative_to(DOCS_DIR).parts
        if any(part in EXCLUDED_DIRS for part in rel_parts):
            continue
        files.append(path)
    return files


def strip_fenced_blocks(lines: list[str]) -> list[tuple[int, str]]:
    """Yield (1-based line_number, line_text) outside fenced code blocks."""
    result: list[tuple[int, str]] = []
    in_fence = False
    fence_char = ""
    fence_len = 0

    for idx, line in enumerate(lines, start=1):
        match = FENCE_RE.match(line)
        if match:
            token = match.group(1)
            if not in_fence:
                in_fence = True
                fence_char = token[0]
                fence_len = len(token)
                continue
            if token[0] == fence_char and len(token) >= fence_len:
                in_fence = False
                continue
        if not in_fence:
            result.append((idx, line))
    return result


def validate_frontmatter(path: Path, lines: list[str], errors: list[str]) -> int:
    """Validate YAML frontmatter and return the 0-based index of the first body line."""
    rel = path.relative_to(REPO_ROOT)
    if not lines or lines[0].strip() != "---":
        errors.append(f"{rel}:1: falta apertura de frontmatter YAML ('---') en la línea 1.")
        return 0

    end_idx: int | None = None
    for idx in range(1, len(lines)):
        if lines[idx].strip() == "---":
            end_idx = idx
            break

    if end_idx is None:
        errors.append(f"{rel}:1: falta cierre de frontmatter YAML ('---').")
        return 0

    meta: dict[str, str] = {}
    for idx in range(1, end_idx):
        raw = lines[idx].strip()
        if not raw or raw.startswith("#"):
            continue
        if ":" not in raw:
            errors.append(f"{rel}:{idx + 1}: línea inválida en frontmatter YAML: {raw!r}")
            continue
        key, value = raw.split(":", 1)
        meta[key.strip()] = value.strip().strip("'\"")

    for required in ("title", "slug", "description"):
        if not meta.get(required):
            errors.append(f"{rel}: frontmatter sin clave obligatoria '{required}'.")

    slug = meta.get("slug", "")
    if slug and not SLUG_RE.match(slug):
        errors.append(
            f"{rel}: slug inválido {slug!r}; debe estar en minúsculas y separado por guiones."
        )

    return end_idx + 1


def validate_h1(path: Path, body_lines: list[str], line_offset: int, errors: list[str]) -> None:
    rel = path.relative_to(REPO_ROOT)
    h1_lines: list[int] = []
    for rel_line_no, text in strip_fenced_blocks(body_lines):
        if text.startswith("# ") and not text.startswith("##"):
            h1_lines.append(line_offset + rel_line_no)

    if len(h1_lines) == 0:
        errors.append(f"{rel}: falta encabezado principal '# '.")
    elif len(h1_lines) > 1:
        joined = ", ".join(str(n) for n in h1_lines)
        errors.append(f"{rel}: debe tener un único encabezado '# ' (encontrados en líneas {joined}).")


def validate_relative_links(path: Path, lines: list[str], errors: list[str]) -> None:
    rel = path.relative_to(REPO_ROOT)
    for line_no, text in strip_fenced_blocks(lines):
        # Remove inline code spans so literal examples don't trigger false positives.
        cleaned = re.sub(r"`[^`]*`", "", text)
        for match in LINK_RE.finditer(cleaned):
            raw_target = match.group(1).strip()
            if not raw_target:
                continue
            # Strip optional Markdown link title: (path "title")
            target = raw_target.split()[0].strip("<>")
            if target.startswith(("#", "http://", "https://", "mailto:", "tel:")):
                continue

            path_part = unquote(target.split("#", 1)[0].split("?", 1)[0])
            if not path_part:
                continue

            resolved = (path.parent / path_part).resolve()
            if not resolved.exists():
                errors.append(
                    f"{rel}:{line_no}: enlace relativo roto -> {target!r} (no existe {resolved.relative_to(REPO_ROOT) if resolved.is_relative_to(REPO_ROOT) else resolved})."
                )


def main() -> int:
    errors: list[str] = []
    doc_files = iter_doc_files()

    if not doc_files:
        errors.append("No se encontraron archivos Markdown en docs/.")

    for doc_path in doc_files:
        lines = doc_path.read_text(encoding="utf-8").splitlines()
        body_start = validate_frontmatter(doc_path, lines, errors)
        validate_h1(doc_path, lines[body_start:], body_start, errors)
        validate_relative_links(doc_path, lines, errors)

    readme = REPO_ROOT / "README.md"
    if readme.is_file():
        readme_lines = readme.read_text(encoding="utf-8").splitlines()
        validate_relative_links(readme, readme_lines, errors)
    else:
        errors.append("No existe README.md en la raíz del repositorio.")

    if errors:
        print("Error en validación de documentación:", file=sys.stderr)
        for err in errors:
            print(f"  - {err}", file=sys.stderr)
        return 1

    print(f"Documentación válida: {len(doc_files)} archivos en docs/ + README.md verificados.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
