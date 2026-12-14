# -*- coding: utf-8 -*-
"""Import the reviewed PlantUML model into the shared model registry."""

import re

from .core import Model, parse_params

PKG_MAP = {
    "1. Enums": "Enums",
    "2. Models / Entities": "Models",
    "3. Services (Business Logic Layer)": "Services",
    "4. Controllers (Presentation Layer)": "Controllers",
    "5. External Clients & Helpers": "External",
}

RE_PKG = re.compile(r'^package\s+"([^"]+)"')
RE_CLASS = re.compile(r'^\s*class\s+(\w+)(?:\s+<<([^>]+)>>)?\s*\{')
RE_REL = re.compile(r'^(\w+)\s+"([^"]*)"\s+([-.a-zA-Z*>]+)\s+"([^"]*)"\s+(\w+)(?:\s*:\s*(.+))?$')
RE_DEP = re.compile(r'^(\w+)\s+\.(?:left|right|down|up)\.>\s+(\w+)$')


def load_puml(path, model=None):
    model = model or Model()
    pkg = None
    cls = None
    with open(path, encoding="utf-8") as fh:
        for raw in fh:
            line = raw.rstrip("\n")
            if not line.strip() or line.lstrip().startswith("'"):
                continue
            m = RE_PKG.match(line.strip())
            if m:
                pkg = PKG_MAP.get(m.group(1), m.group(1))
                cls = None
                continue
            m = RE_CLASS.match(line)
            if m:
                name, kind = m.group(1), (m.group(2) or "class")
                kind = {"enumeration": "enum", "entity": "entity", "service": "service",
                        "controller": "controller", "client": "client", "helper": "client"}.get(kind, kind)
                if pkg == "Controllers":
                    cls = None          # controllers are defined explicitly in the final model
                    continue
                cls = model.add_class(name, pkg or "Models", kind)
                continue
            if line == "}":
                pkg = None
                cls = None
                continue
            if line.strip() == "}" and cls is not None:
                cls = None
                continue
            if cls is None:
                m = RE_REL.match(line.strip())
                if m:
                    a, am, arrow, bm, b, label = m.groups()
                    kind = "composition" if "*" in arrow else "association"
                    model.add_rel(a.strip(), b.strip(), am.strip(), bm.strip(),
                                  (label or "").strip(), kind)
                    continue
                m = RE_DEP.match(line.strip())
                if m:
                    a, b = m.groups()
                    if a in model.classes and b in model.classes:
                        model.add_dep(a, b)
                    continue
                continue
            body = line.strip()
            if cls.kind == "enum":
                if re.match(r'^\w+$', body):
                    model.add_lit(cls.name, body)
                continue
            if not body or body.startswith("note"):
                continue
            vis = "+"
            if body[0] in "+-#~":
                vis, body = body[0], body[1:].strip()
            if "(" in body:
                left, rest = body.split("(", 1)
                name = left.strip()
                if ")" in rest:
                    params_txt, ret = rest.split(")", 1)
                else:
                    params_txt, ret = rest, ""
                ret = ret.strip()
                if ret.startswith(":"):
                    ret = ret[1:].strip()
                if ret == "":
                    ret = "void"
                model.add_op(cls.name, name, ret, parse_params(params_txt), vis)
            else:
                if ":" in body:
                    name, type_ = body.split(":", 1)
                    model.add_attr(cls.name, name.strip(), type_.strip(), vis)
                else:
                    model.add_attr(cls.name, body, "", vis)
    return model


def rename(model, old, new):
    if old not in model.classes:
        return
    c = model.classes.pop(old)
    c.name = new
    model.classes[new] = c
    # keep insertion order roughly
    for r in model.rels + model.deps:
        if isinstance(r, dict):
            if r["from"] == old:
                r["from"] = new
            if r["to"] == old:
                r["to"] = new
        else:
            pass
    model.deps = [(new if a == old else a, new if b == old else b, l) for a, b, l in model.deps]


def post_process(model):
    rename(model, "FavoriteService", "WishlistService")
    # Re-point dependency tuples that referenced the renamed class
    model.deps = [(a, b, l) for a, b, l in model.deps
                  if a in model.classes and b in model.classes]
    return model
