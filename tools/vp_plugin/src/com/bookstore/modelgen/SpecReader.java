package com.bookstore.modelgen;

import java.io.BufferedReader;
import java.io.FileInputStream;
import java.io.InputStreamReader;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/** Reads the pipe separated model spec produced by tools/bsmodel. */
public class SpecReader {

    public static class Attr {
        public String vis, name, type;
    }

    public static class Op {
        public String vis, name, ret;
        public List<String[]> params = new ArrayList<String[]>();
    }

    public static class Cls {
        public String pkg, name, kind, color, note = "";
        public List<Attr> attrs = new ArrayList<Attr>();
        public List<Op> ops = new ArrayList<Op>();
        public List<String> lits = new ArrayList<String>();
    }

    public static class Rel {
        public String from, to, fromMult, toMult, name, kind, fromRole, toRole;
    }

    public static class Dep {
        public String from, to, label = "";
    }

    public static class Box {
        public String pkg;
        public int x, y, w, h;
    }

    public static class Shape {
        public String cls;
        public int x, y, w, h;
    }

    public static class Diag {
        public String name;
        public int w, h;
        public List<Box> boxes = new ArrayList<Box>();
        public List<Shape> shapes = new ArrayList<Shape>();
        public List<Dep> deps = new ArrayList<Dep>();
        public List<String[]> rels = new ArrayList<String[]>();
    }

    public static class Spec {
        public Map<String, String[]> packages = new LinkedHashMap<String, String[]>();
        public Map<String, Cls> classes = new LinkedHashMap<String, Cls>();
        public List<Rel> rels = new ArrayList<Rel>();
        public List<Dep> deps = new ArrayList<Dep>();
        public List<Diag> diagrams = new ArrayList<Diag>();
    }

    private static String[] split(String line) {
        return line.split("\\|", -1);
    }

    private static String unescape(String s) {
        return s.replace("\\n", "\n");
    }

    public static Spec read(String path) throws Exception {
        Spec spec = new Spec();
        BufferedReader br = new BufferedReader(new InputStreamReader(
                new FileInputStream(path), "UTF-8"));
        Map<String, Diag> diagrams = new LinkedHashMap<String, Diag>();
        try {
            String line;
            while ((line = br.readLine()) != null) {
                if (line.trim().length() == 0) continue;
                String[] p = split(line);
                String tag = p[0];
                if ("PKG".equals(tag)) {
                    spec.packages.put(p[1], new String[] { p[2], unescape(p[3]) });
                } else if ("CLS".equals(tag)) {
                    Cls c = new Cls();
                    c.pkg = p[1]; c.name = p[2]; c.kind = p[3]; c.color = p[4];
                    if (p.length > 5) c.note = unescape(p[5]);
                    spec.classes.put(c.name, c);
                } else if ("LIT".equals(tag)) {
                    spec.classes.get(p[1]).lits.add(unescape(p[2]));
                } else if ("ATTR".equals(tag)) {
                    Attr a = new Attr();
                    a.vis = p[2]; a.name = p[3]; a.type = p.length > 4 ? p[4] : "";
                    spec.classes.get(p[1]).attrs.add(a);
                } else if ("OP".equals(tag)) {
                    Op o = new Op();
                    o.vis = p[2]; o.name = p[3]; o.ret = p[4];
                    if (p.length > 5 && p[5].length() > 0) {
                        for (String one : p[5].split(";")) {
                            int k = one.indexOf(':');
                            if (k >= 0) o.params.add(new String[] { one.substring(0, k), one.substring(k + 1) });
                            else o.params.add(new String[] { one, "" });
                        }
                    }
                    spec.classes.get(p[1]).ops.add(o);
                } else if ("REL".equals(tag)) {
                    Rel r = new Rel();
                    r.from = p[1]; r.to = p[2]; r.fromMult = p[3]; r.toMult = p[4];
                    r.name = unescape(p[5]); r.kind = p[6];
                    r.fromRole = p.length > 7 ? p[7] : "";
                    r.toRole = p.length > 8 ? p[8] : "";
                    spec.rels.add(r);
                } else if ("DEP".equals(tag)) {
                    Dep d = new Dep();
                    d.from = p[1]; d.to = p[2];
                    if (p.length > 3) d.label = unescape(p[3]);
                    spec.deps.add(d);
                } else if ("DIAG".equals(tag)) {
                    Diag d = new Diag();
                    d.name = p[1]; d.w = Integer.parseInt(p[2]); d.h = Integer.parseInt(p[3]);
                    diagrams.put(d.name, d);
                    spec.diagrams.add(d);
                } else if ("BOX".equals(tag)) {
                    Box b = new Box();
                    b.pkg = p[2];
                    b.x = Integer.parseInt(p[3]); b.y = Integer.parseInt(p[4]);
                    b.w = Integer.parseInt(p[5]); b.h = Integer.parseInt(p[6]);
                    diagrams.get(p[1]).boxes.add(b);
                } else if ("SHP".equals(tag)) {
                    Shape s = new Shape();
                    s.cls = p[2];
                    s.x = Integer.parseInt(p[3]); s.y = Integer.parseInt(p[4]);
                    s.w = Integer.parseInt(p[5]); s.h = Integer.parseInt(p[6]);
                    diagrams.get(p[1]).shapes.add(s);
                } else if ("DDEP".equals(tag)) {
                    Dep d = new Dep();
                    d.from = p[2]; d.to = p[3];
                    diagrams.get(p[1]).deps.add(d);
                } else if ("DREL".equals(tag)) {
                    diagrams.get(p[1]).rels.add(new String[] { p[2], p[3] });
                }
            }
        } finally {
            br.close();
        }
        return spec;
    }
}
