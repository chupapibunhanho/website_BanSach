# -*- coding: utf-8 -*-
"""Build the full BookStore model spec consumed by the Visual Paradigm plugin."""

import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, ROOT)

from tools.bsmodel import extras_a, extras_b, extras_clients, extras_controllers
from tools.bsmodel import extras_relations, extras_services
from tools.bsmodel.puml_import import load_puml, post_process
from tools.bsmodel.spec_writer import write_spec


def build_model():
    m = post_process(load_puml(os.path.join(ROOT, "BookStore_ClassDiagram.puml")))
    extras_a.build(m)          # 8th enum + auth/book/cart DTOs
    extras_b.build(m)          # order/admin/response DTOs
    extras_services.build(m)   # 11 extra services -> 23
    extras_controllers.build(m)  # 19 controllers
    extras_clients.build(m)    # GeminiClient + 5 infra
    extras_relations.build(m)  # dependencies
    return m


def main():
    m = build_model()
    out = os.path.join(ROOT, "build")
    os.makedirs(out, exist_ok=True)
    spec = os.path.join(out, "bookstore_model.spec")
    n = write_spec(m, spec)
    counts = {}
    for c in m.classes.values():
        counts[c.pkg] = counts.get(c.pkg, 0) + 1
    print("classes=%d relations=%d dependencies=%d spec_lines=%d" %
          (len(m.classes), len(m.rels), len(m.deps), n))
    print("packages:", counts)
    print("spec:", spec)


if __name__ == "__main__":
    main()
