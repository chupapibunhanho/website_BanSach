# -*- coding: utf-8 -*-
"""Core data structures for the BookStore model spec (shared by VPP + XMI)."""

from collections import OrderedDict

# ---------------------------------------------------------------- palette
C_ENUM = "#DDEBF7"        # light blue  - Enums
C_CONTROLLER = "#DDEBF7"  # light blue  - Controllers
C_SERVICE = "#E2EFDA"     # light green - Services + GeminiClient
C_MODEL = "#FFF2CC"       # light yellow- Models / Entities
C_DTO = "#EDEDED"         # light grey  - DTOs / contracts
C_CLIENT = "#FCE4D6"      # light pink  - External clients
C_INFRA = "#E7E6E6"       # grey        - Infrastructure
C_PKG = "#FAFAFA"         # package body

KIND_COLOR = {
    "enum": C_ENUM,
    "controller": C_CONTROLLER,
    "service": C_SERVICE,
    "entity": C_MODEL,
    "dto": C_DTO,
    "client": C_CLIENT,
    "infra": C_INFRA,
}

PACKAGE_ORDER = ["Enums", "Models", "DTOs", "Services", "Controllers", "External", "Infra"]

PACKAGE_META = OrderedDict([
    ("Enums",       (C_ENUM,       "1. Enums - miền giá trị cố định (status/type + error codes)")),
    ("Models",      (C_MODEL,      "2. Models / Entities - ánh xạ 1-1 với 18 bảng BookStoreDb.sql")),
    ("DTOs",        (C_DTO,        "3. DTOs / ViewModels - request & response contract của 80 API")),
    ("Services",    (C_SERVICE,    "4. Services (BLL) - CRUD + nghiệp vụ, transaction, workflow")),
    ("Controllers", (C_CONTROLLER, "5. Controllers (Presentation) - route tương ứng 80 API")),
    ("External",    (C_CLIENT,     "6. External Clients - thanh toán, email, lưu trữ, Gemini AI")),
    ("Infra",       (C_INFRA,      "7. Infrastructure - EF DbContext, Repository, UnitOfWork, Session")),
])


class Attr(object):
    __slots__ = ("name", "type", "vis")

    def __init__(self, name, type_, vis="+"):
        self.name = name
        self.type = type_
        self.vis = vis


class Op(object):
    __slots__ = ("name", "ret", "params", "vis")

    def __init__(self, name, ret="void", params=None, vis="+"):
        self.name = name
        self.ret = ret
        self.params = list(params or [])
        self.vis = vis

    def param_spec(self):
        return ";".join("%s:%s" % (n, t) if n else t for n, t in self.params)


class Cls(object):
    __slots__ = ("name", "pkg", "kind", "color", "note", "attrs", "ops", "lits")

    def __init__(self, name, pkg, kind, color=None, note=""):
        self.name = name
        self.pkg = pkg
        self.kind = kind
        self.color = color or KIND_COLOR.get(kind, C_DTO)
        self.note = note
        self.attrs = []
        self.ops = []
        self.lits = []


class Model(object):
    def __init__(self):
        self.packages = OrderedDict()   # name -> (color, desc)
        self.classes = OrderedDict()    # name -> Cls
        self.rels = []                  # dict(from,to,from_mult,to_mult,name,kind,from_role,to_role)
        self.deps = []                  # (from,to,label)
        self.notes = []                 # (text, rel_to_class or None)
        for p in PACKAGE_ORDER:
            color, desc = PACKAGE_META[p]
            self.packages[p] = (color, desc)

    # ------------------------------------------------------------ builders
    def add_class(self, name, pkg, kind, note=""):
        if pkg not in self.packages:
            self.packages[pkg] = (KIND_COLOR.get(kind, C_DTO), pkg)
        c = Cls(name, pkg, kind, note=note)
        self.classes[name] = c
        return c

    def cls(self, name):
        return self.classes[name]

    def add_attr(self, cls, name, type_, vis="+"):
        self.classes[cls].attrs.append(Attr(name, type_, vis))

    def add_op(self, cls, name, ret="void", params=None, vis="+"):
        self.classes[cls].ops.append(Op(name, ret, params, vis))

    def add_lit(self, cls, lit):
        self.classes[cls].lits.append(lit)

    def add_rel(self, a, b, am="1", bm="0..*", name="", kind="association",
                ar="", br=""):
        if a not in self.classes or b not in self.classes:
            raise KeyError("relation endpoint missing: %s -> %s" % (a, b))
        self.rels.append(dict(**{"from": a, "to": b, "from_mult": am, "to_mult": bm,
                                 "name": name, "kind": kind, "from_role": ar,
                                 "to_role": br}))

    def add_dep(self, a, b, label=""):
        if a not in self.classes or b not in self.classes:
            raise KeyError("dependency endpoint missing: %s -> %s" % (a, b))
        self.deps.append((a, b, label))

    def add_note(self, text, anchor=None):
        self.notes.append((text, anchor))


def split_csv(text):
    """Split 'a : int, b : string' on top-level commas."""
    out, depth, cur = [], 0, ""
    for ch in text:
        if ch in "<([":
            depth += 1
        elif ch in ">)]":
            depth -= 1
        if ch == "," and depth == 0:
            out.append(cur.strip())
            cur = ""
        else:
            cur += ch
    if cur.strip():
        out.append(cur.strip())
    return [x for x in out if x]


def parse_params(text):
    """'email : string, password : string' -> [('email','string'), ...]"""
    out = []
    for p in split_csv(text):
        if ":" in p:
            n, t = p.split(":", 1)
            out.append((n.strip(), t.strip()))
        else:
            out.append(("", p.strip()))
    return out
