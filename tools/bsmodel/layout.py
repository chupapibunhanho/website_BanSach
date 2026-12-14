# -*- coding: utf-8 -*-
"""Diagram layouts. Coordinates are computed once here and sent to VP."""

from .core import PACKAGE_META

HEADER = 58
LINE = 21
PAD = 20
MARGIN = 30
GAP_X = 22
GAP_Y = 18


def card_height(c):
    n = len(c.lits) if c.kind == "enum" else len(c.attrs) + len(c.ops)
    return max(84, HEADER + n * LINE + PAD)


def pack(model, pkg, names, x, y, width, cols,
         gapx=GAP_X, gapy=GAP_Y):
    cards = [model.cls(n) for n in names]
    inner = width - 2 * MARGIN
    card_w = int((inner - (cols - 1) * gapx) / cols)
    rows = [cards[i:i + cols] for i in range(0, len(cards), cols)]
    shapes = []
    cy = y + HEADER + 10
    for row in rows:
        h = max(card_height(c) for c in row)
        for i, c in enumerate(row):
            shapes.append({"cls": c.name, "x": x + MARGIN + i * (card_w + gapx),
                           "y": cy, "w": card_w, "h": card_height(c)})
        cy += h + gapy
    box_h = cy - y - gapy + 16
    return {"pkg": pkg, "x": x, "y": y, "w": width, "h": box_h}, shapes


def _by_pkg(model, pkg):
    return [c.name for c in model.classes.values() if c.pkg == pkg]


def _finish(name, boxes, shapes, deps, rels):
    right = max([b["x"] + b["w"] for b in boxes] + [s["x"] + s["w"] for s in shapes])
    bottom = max([b["y"] + b["h"] for b in boxes] + [s["y"] + s["h"] for s in shapes])
    return {"name": name, "boxes": boxes, "shapes": shapes,
            "deps": deps, "rels": rels,
            "canvas": (right + 40, bottom + 40)}


def complete(model):
    boxes, shapes = [], []
    y = 40
    b, s = pack(model, "Enums", _by_pkg(model, "Enums"), 40, y, 2280, 4)
    boxes.append(b); shapes += s
    y = b["y"] + b["h"] + 28
    b, s = pack(model, "Models", _by_pkg(model, "Models"), 40, y, 2280, 4)
    boxes.append(b); shapes += s
    y = b["y"] + b["h"] + 28
    b, s = pack(model, "DTOs", _by_pkg(model, "DTOs"), 40, y, 2280, 4)
    boxes.append(b); shapes += s

    x2 = 40 + 2280 + 40
    y2 = 40
    b, s = pack(model, "Services", _by_pkg(model, "Services"), x2, y2, 2080, 3)
    boxes.append(b); shapes += s
    y2 = b["y"] + b["h"] + 28
    b, s = pack(model, "Controllers", _by_pkg(model, "Controllers"), x2, y2, 2080, 3)
    boxes.append(b); shapes += s
    y2 = b["y"] + b["h"] + 28
    b, s = pack(model, "External", _by_pkg(model, "External"), x2, y2, 2080, 2)
    boxes.append(b); shapes += s
    y2 = b["y"] + b["h"] + 28
    b, s = pack(model, "Infra", _by_pkg(model, "Infra"), x2, y2, 2080, 2)
    boxes.append(b); shapes += s

    included = set(c.name for c in model.classes.values())
    deps = [d for d in model.deps if d[0] in included and d[1] in included]
    return _finish("BookStore - Complete Class Diagram", boxes, shapes, deps, list(model.rels))


def domain(model):
    boxes, shapes = [], []
    b, s = pack(model, "Enums", _by_pkg(model, "Enums"), 40, 40, 2300, 4)
    boxes.append(b); shapes += s
    y = b["y"] + b["h"] + 28
    b, s = pack(model, "Models", _by_pkg(model, "Models"), 40, y, 2300, 4)
    boxes.append(b); shapes += s
    return _finish("BookStore - Domain Model (18 entities)", boxes, shapes, [], list(model.rels))


def dto_diagram(model):
    boxes, shapes = [], []
    b, s = pack(model, "Enums", _by_pkg(model, "Enums"), 40, 40, 2400, 4)
    boxes.append(b); shapes += s
    y = b["y"] + b["h"] + 28
    b, s = pack(model, "DTOs", _by_pkg(model, "DTOs"), 40, y, 2400, 5)
    boxes.append(b); shapes += s
    return _finish("BookStore - DTOs & Contracts", boxes, shapes, [], [])


def architecture(model):
    boxes, shapes = [], []
    b, s = pack(model, "Controllers", _by_pkg(model, "Controllers"), 40, 40, 2600, 3)
    boxes.append(b); shapes += s
    y = b["y"] + b["h"] + 28
    b, s = pack(model, "Services", _by_pkg(model, "Services"), 40, y, 2600, 3)
    boxes.append(b); shapes += s
    y = b["y"] + b["h"] + 28
    b, s = pack(model, "External", _by_pkg(model, "External"), 40, y, 1260, 2)
    boxes.append(b); shapes += s
    b2, s2 = pack(model, "Infra", _by_pkg(model, "Infra"), 1360, y, 1280, 2)
    boxes.append(b2); shapes += s2
    included = set(x["cls"] for x in shapes)
    deps = [d for d in model.deps if d[0] in included and d[1] in included]
    return _finish("BookStore - Services & Controllers Architecture", boxes, shapes, deps, [])


def all_diagrams(model):
    return [complete(model), domain(model), dto_diagram(model), architecture(model)]
