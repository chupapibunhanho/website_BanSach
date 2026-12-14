# -*- coding: utf-8 -*-
"""Serialize the model + layouts into the line based spec read by the VP plugin."""

from . import layout


def esc(s):
    return str(s).replace("\r", " ").replace("\n", "\\n").replace("|", "/")


def write_spec(model, path):
    lines = []
    for name, (color, desc) in model.packages.items():
        lines.append("PKG|%s|%s|%s" % (name, color, esc(desc)))

    for c in model.classes.values():
        lines.append("CLS|%s|%s|%s|%s|%s" % (c.pkg, c.name, c.kind, c.color, esc(c.note)))
        for lit in c.lits:
            lines.append("LIT|%s|%s" % (c.name, esc(lit)))
        for a in c.attrs:
            lines.append("ATTR|%s|%s|%s|%s" % (c.name, a.vis, esc(a.name), esc(a.type)))
        for o in c.ops:
            lines.append("OP|%s|%s|%s|%s|%s" % (c.name, o.vis, esc(o.name), esc(o.ret), esc(o.param_spec())))

    for r in model.rels:
        lines.append("REL|%s|%s|%s|%s|%s|%s|%s|%s" % (
            r["from"], r["to"], r["from_mult"], r["to_mult"], esc(r["name"]),
            r["kind"], esc(r["from_role"]), esc(r["to_role"])))

    for a, b, label in model.deps:
        lines.append("DEP|%s|%s|%s" % (a, b, esc(label)))

    for d in layout.all_diagrams(model):
        lines.append("DIAG|%s|%d|%d" % (d["name"], d["canvas"][0], d["canvas"][1]))
        for b in d["boxes"]:
            lines.append("BOX|%s|%s|%d|%d|%d|%d" % (
                d["name"], b["pkg"], b["x"], b["y"], b["w"], b["h"]))
        for s in d["shapes"]:
            lines.append("SHP|%s|%s|%d|%d|%d|%d" % (
                d["name"], s["cls"], s["x"], s["y"], s["w"], s["h"]))
        for a, b, _l in d["deps"]:
            lines.append("DDEP|%s|%s|%s" % (d["name"], a, b))
        for r in d["rels"]:
            lines.append("DREL|%s|%s|%s" % (d["name"], r["from"], r["to"]))

    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(lines) + "\n")
    return len(lines)
