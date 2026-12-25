# -*- coding: utf-8 -*-
"""Конвертер Markdown -> DOCX на базе docxgen. Без внешних зависимостей."""
import re, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from docxgen import Docx


def clean(s):
    """Убираем markdown-разметку, которую docxgen не умеет."""
    s = s.replace('`', '')
    s = re.sub(r'\[([^\]]+)\]\([^)]+\)', r'\1', s)   # ссылки -> текст
    return s.strip()


def is_table_sep(line):
    return bool(re.match(r'^\|[\s:\-|]+\|\s*$', line))


def split_row(line):
    line = line.strip()
    if line.startswith('|'):
        line = line[1:]
    if line.endswith('|'):
        line = line[:-1]
    return [c.strip() for c in line.split('|')]


def convert(md_path, out_path, title='Документ'):
    lines = open(md_path, encoding='utf-8').read().split('\n')
    d = Docx()
    i = 0
    n = len(lines)

    while i < n:
        raw = lines[i]
        line = raw.rstrip()

        # --- код ---
        if line.startswith('```'):
            i += 1
            buf = []
            while i < n and not lines[i].startswith('```'):
                buf.append(lines[i])
                i += 1
            i += 1
            if buf:
                d.code('\n'.join(buf))
            continue

        # --- таблица ---
        if line.startswith('|') and i + 1 < n and is_table_sep(lines[i + 1]):
            header = [clean(c) for c in split_row(line)]
            rows = []
            i += 2
            while i < n and lines[i].strip().startswith('|'):
                rows.append([clean(c) for c in split_row(lines[i])])
                i += 1
            cols = len(header)
            width = 9600 // max(1, cols)
            widths = [width] * cols
            d.table(header, rows, widths=widths, font_size=15)
            continue

        # --- заголовки ---
        if line.startswith('### '):
            d.h3(clean(line[4:])); i += 1; continue
        if line.startswith('## '):
            d.h2(clean(line[3:])); i += 1; continue
        if line.startswith('# '):
            d.h1(clean(line[2:])); i += 1; continue

        # --- цитата / врезка ---
        if line.startswith('> '):
            d.callout(clean(line[2:])); i += 1; continue

        # --- горизонтальная линия ---
        if re.match(r'^-{3,}\s*$', line):
            d.hr(); i += 1; continue

        # --- списки ---
        if re.match(r'^[-*]\s+', line):
            d.bullets([clean(re.sub(r'^[-*]\s+', '', line))]); i += 1; continue
        if re.match(r'^\d+\.\s+', line):
            d.p(clean(line), style='Bullet'); i += 1; continue

        # --- пустая строка ---
        if not line.strip():
            i += 1; continue

        # --- обычный абзац ---
        d.p(clean(line))
        i += 1

    d.save(out_path, title=title)
    return out_path


if __name__ == '__main__':
    tools_dir = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(tools_dir)
    src = os.path.join(root, 'docs', 'HANDOFF.md')
    dst = os.path.join(root, 'docs', 'Поля_Сражений_HANDOFF.docx')
    convert(src, dst, title='Поля Сражений: передача знаний')
    print('saved:', dst, os.path.getsize(dst), 'bytes')
