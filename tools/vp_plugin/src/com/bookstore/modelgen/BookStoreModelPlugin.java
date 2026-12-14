package com.bookstore.modelgen;

import java.awt.Color;
import java.io.File;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.nio.file.StandardOpenOption;
import java.util.HashMap;
import java.util.Iterator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import com.vp.plugin.ApplicationManager;
import com.vp.plugin.DiagramManager;
import com.vp.plugin.VPPlugin;
import com.vp.plugin.VPPluginCommandLineSupport;
import com.vp.plugin.VPPluginInfo;
import com.vp.plugin.diagram.IDiagramElement;
import com.vp.plugin.diagram.IDiagramUIModel;
import com.vp.plugin.diagram.IShapeUIModel;
import com.vp.plugin.diagram.connector.IAssociationUIModel;
import com.vp.plugin.diagram.connector.IDependencyUIModel;
import com.vp.plugin.diagram.format.IFillColor;
import com.vp.plugin.diagram.format.IShapeUIModelFillColor;
import com.vp.plugin.diagram.shape.IClassUIModel;
import com.vp.plugin.diagram.shape.IPackageUIModel;
import com.vp.plugin.model.IAssociation;
import com.vp.plugin.model.IAssociationEnd;
import com.vp.plugin.model.IAttribute;
import com.vp.plugin.model.IClass;
import com.vp.plugin.model.IDependency;
import com.vp.plugin.model.IEnumerationLiteral;
import com.vp.plugin.model.IOperation;
import com.vp.plugin.model.IPackage;
import com.vp.plugin.model.IParameter;
import com.vp.plugin.model.IProject;
import com.vp.plugin.model.factory.IModelElementFactory;

public class BookStoreModelPlugin implements VPPlugin, VPPluginCommandLineSupport {

    private static final String BASE = "C:/UserHome/Project/C#Winform/website_BanSach";
    private static final String SPEC_PATH = BASE + "/build/bookstore_model.spec";
    private static final String LOG_PATH = BASE + "/build/vp_build_log.txt";

    private final StringBuilder log = new StringBuilder();

    private static Color hex(String value) {
        String s = value.startsWith("#") ? value.substring(1) : value;
        return new Color(Integer.parseInt(s.substring(0, 2), 16),
                Integer.parseInt(s.substring(2, 4), 16),
                Integer.parseInt(s.substring(4, 6), 16));
    }

    private static void fill(IShapeUIModel shape, Color color) {
        IShapeUIModelFillColor fc = shape.getFillColor();
        fc.setType(IFillColor.TYPE_SOLID, true);
        fc.setColor1(color, true);
        fc.setColor2(color, true);
        fc.setTransparency(IFillColor.OPAQUE, true);
        fc.applySetting();
    }

    private static String visibility(String v) {
        if ("-".equals(v)) return IAttribute.VISIBILITY_PRIVATE;
        if ("#".equals(v)) return IAttribute.VISIBILITY_PROTECTED;
        if ("~".equals(v)) return IAttribute.VISIBILITY_PACKAGE;
        return IAttribute.VISIBILITY_PUBLIC;
    }

    private static String opVisibility(String v) {
        if ("-".equals(v)) return IOperation.VISIBILITY_PRIVATE;
        if ("#".equals(v)) return IOperation.VISIBILITY_PROTECTED;
        if ("~".equals(v)) return IOperation.VISIBILITY_PACKAGE;
        return IOperation.VISIBILITY_PUBLIC;
    }

    @Override
    public void loaded(VPPluginInfo info) { }

    @Override
    public void unloaded() { }

    @Override
    public void invoke(String[] args) {
        boolean saved = false;
        try {
            String specPath = SPEC_PATH;
            if (args != null && args.length > 0 && args[0].length() > 0) {
                specPath = args[0];
            }
            log.append("spec=").append(specPath).append("\n");
            SpecReader.Spec spec = SpecReader.read(specPath);
            log.append("parsed classes=").append(spec.classes.size())
               .append(" rels=").append(spec.rels.size())
               .append(" deps=").append(spec.deps.size())
               .append(" diagrams=").append(spec.diagrams.size()).append("\n");

            IProject project = ApplicationManager.instance().getProjectManager().getProject();
            IModelElementFactory f = IModelElementFactory.instance();
            DiagramManager dm = ApplicationManager.instance().getDiagramManager();
            log.append("project=").append(project.getName()).append("\n");

            // ---------------------------------------------------------- packages
            Map<String, IPackage> packages = new LinkedHashMap<String, IPackage>();
            for (Map.Entry<String, String[]> e : spec.packages.entrySet()) {
                try {
                    IPackage pkg = f.createPackage();
                    pkg.setName(e.getKey());
                    pkg.setDocumentation(e.getValue()[1]);
                    packages.put(e.getKey(), pkg);
                } catch (Throwable t) {
                    log.append("ERR package ").append(e.getKey()).append(": ").append(t).append("\n");
                }
            }

            // ---------------------------------------------------------- classes
            Map<String, IClass> classes = new LinkedHashMap<String, IClass>();
            for (SpecReader.Cls cs : spec.classes.values()) {
                try {
                    IClass c = f.createClass();
                    c.setName(cs.name);
                    if (cs.note != null && cs.note.length() > 0) c.setDocumentation(cs.note);
                    IPackage pkg = packages.get(cs.pkg);
                    if (pkg != null) pkg.addChild(c);

                    if ("enum".equals(cs.kind)) {
                        try { c.addStereotype("enumeration"); } catch (Throwable ignored) { }
                        for (String lit : cs.lits) {
                            IEnumerationLiteral el = f.createEnumerationLiteral();
                            el.setName(lit);
                            c.addEnumerationLiteral(el);
                        }
                    }

                    for (SpecReader.Attr a : cs.attrs) {
                        IAttribute at = c.createAttribute();
                        at.setName(a.name);
                        at.setType(a.type);
                        at.setVisibility(visibility(a.vis));
                    }
                    for (SpecReader.Op o : cs.ops) {
                        IOperation op = c.createOperation();
                        op.setName(o.name);
                        op.setVisibility(opVisibility(o.vis));
                        op.setReturnType(o.ret);
                        for (String[] prm : o.params) {
                            IParameter p = op.createParameter();
                            p.setName(prm[0]);
                            p.setType(prm[1]);
                        }
                    }
                    classes.put(cs.name, c);
                } catch (Throwable t) {
                    log.append("ERR class ").append(cs.name).append(": ").append(t).append("\n");
                }
            }
            log.append("classes created=").append(classes.size()).append("\n");

            // ---------------------------------------------------------- associations
            Map<String, IAssociation> associations = new HashMap<String, IAssociation>();
            for (SpecReader.Rel r : spec.rels) {
                try {
                    IAssociation assoc = f.createAssociation();
                    if (r.name != null && r.name.length() > 0) assoc.setName(r.name);
                    assoc.setFrom(classes.get(r.from));
                    assoc.setTo(classes.get(r.to));
                    IAssociationEnd fe = (IAssociationEnd) assoc.getFromEnd();
                    IAssociationEnd te = (IAssociationEnd) assoc.getToEnd();
                    if (r.fromMult != null && r.fromMult.length() > 0) fe.setMultiplicity(r.fromMult);
                    if (r.toMult != null && r.toMult.length() > 0) te.setMultiplicity(r.toMult);
                    if (r.fromRole != null && r.fromRole.length() > 0) fe.setName(r.fromRole);
                    if (r.toRole != null && r.toRole.length() > 0) te.setName(r.toRole);
                    if ("composition".equals(r.kind)) {
                        fe.setAggregationKind(IAssociationEnd.AGGREGATION_KIND_COMPOSITED);
                    } else if ("aggregation".equals(r.kind)) {
                        fe.setAggregationKind(IAssociationEnd.AGGREGATION_KIND_SHARED);
                    }
                    associations.put(r.from + "\u0001" + r.to, assoc);
                } catch (Throwable t) {
                    log.append("ERR rel ").append(r.from).append("->").append(r.to)
                       .append(": ").append(t).append("\n");
                }
            }
            log.append("associations created=").append(associations.size()).append("\n");

            // ---------------------------------------------------------- dependencies
            Map<String, IDependency> dependencies = new HashMap<String, IDependency>();
            for (SpecReader.Dep d : spec.deps) {
                try {
                    IDependency dep = f.createDependency();
                    dep.setFrom(classes.get(d.from));
                    dep.setTo(classes.get(d.to));
                    dependencies.put(d.from + "\u0001" + d.to, dep);
                } catch (Throwable t) {
                    log.append("ERR dep ").append(d.from).append("->").append(d.to)
                       .append(": ").append(t).append("\n");
                }
            }
            log.append("dependencies created=").append(dependencies.size()).append("\n");

            // ---------------------------------------------------------- diagrams
            IDiagramUIModel reusable = findEmptyClassDiagram(project);
            for (SpecReader.Diag ds : spec.diagrams) {
                IDiagramUIModel diagram;
                if (reusable != null) {
                    diagram = reusable;
                    reusable = null;
                } else {
                    diagram = dm.createDiagram(DiagramManager.DIAGRAM_TYPE_CLASS_DIAGRAM);
                }
                diagram.setName(ds.name);
                log.append("diagram=").append(ds.name)
                   .append(" shapes=").append(ds.shapes.size()).append("\n");

                Map<String, IPackageUIModel> packageShapes = new HashMap<String, IPackageUIModel>();
                for (SpecReader.Box b : ds.boxes) {
                    try {
                        IPackage pkg = packages.get(b.pkg);
                        if (pkg == null) continue;
                        IPackageUIModel ps = (IPackageUIModel) dm.createDiagramElement(diagram, pkg);
                        ps.setBounds(b.x, b.y, b.w, b.h);
                        fill(ps, new Color(0xFA, 0xFA, 0xFA));
                        packageShapes.put(b.pkg, ps);
                    } catch (Throwable t) {
                        log.append("ERR box ").append(b.pkg).append(": ").append(t).append("\n");
                    }
                }

                Map<String, IShapeUIModel> shapes = new HashMap<String, IShapeUIModel>();
                for (SpecReader.Shape ss : ds.shapes) {
                    try {
                        IClass c = classes.get(ss.cls);
                        if (c == null) continue;
                        IClassUIModel shape = (IClassUIModel) dm.createDiagramElement(diagram, c);
                        shape.setBounds(ss.x, ss.y, ss.w, ss.h);
                        fill(shape, hex(spec.classes.get(ss.cls).color));
                        try { shape.getElementFont().setSize(10); } catch (Throwable ignored) { }
                        shapes.put(ss.cls, shape);
                    } catch (Throwable t) {
                        log.append("ERR shape ").append(ss.cls).append(": ").append(t).append("\n");
                    }
                }

                for (String[] rr : ds.rels) {
                    try {
                        IAssociation assoc = associations.get(rr[0] + "\u0001" + rr[1]);
                        IShapeUIModel from = shapes.get(rr[0]);
                        IShapeUIModel to = shapes.get(rr[1]);
                        if (assoc != null && from != null && to != null) {
                            IAssociationUIModel conn = (IAssociationUIModel)
                                    dm.createConnector(diagram, assoc, from, to, null);
                            conn.setRequestResetCaption(true);
                        }
                    } catch (Throwable t) {
                        log.append("ERR relconn ").append(rr[0]).append("->").append(rr[1])
                           .append(": ").append(t).append("\n");
                    }
                }

                for (SpecReader.Dep dd : ds.deps) {
                    try {
                        IDependency dep = dependencies.get(dd.from + "\u0001" + dd.to);
                        IShapeUIModel from = shapes.get(dd.from);
                        IShapeUIModel to = shapes.get(dd.to);
                        if (dep != null && from != null && to != null) {
                            IDependencyUIModel conn = (IDependencyUIModel)
                                    dm.createConnector(diagram, dep, from, to, null);
                            conn.setRequestResetCaption(true);
                        }
                    } catch (Throwable t) {
                        log.append("ERR depconn ").append(dd.from).append("->").append(dd.to)
                           .append(": ").append(t).append("\n");
                    }
                }
            }

            saved = ApplicationManager.instance().getProjectManager().saveProject();
            log.append("saved=").append(saved).append("\n");
        } catch (Throwable t) {
            log.append("FATAL: ").append(t.toString()).append("\n");
            StackTraceElement[] st = t.getStackTrace();
            for (int i = 0; i < Math.min(st.length, 30); i++) {
                log.append("  at ").append(st[i]).append("\n");
            }
        } finally {
            try {
                Files.write(Paths.get(LOG_PATH), log.toString().getBytes("UTF-8"),
                        StandardOpenOption.CREATE, StandardOpenOption.TRUNCATE_EXISTING);
            } catch (Exception ignored) { }
        }
    }

    private IDiagramUIModel findEmptyClassDiagram(IProject project) {
        try {
            Iterator<?> it = project.diagramIterator();
            while (it.hasNext()) {
                Object o = it.next();
                if (o instanceof IDiagramUIModel) {
                    IDiagramUIModel d = (IDiagramUIModel) o;
                    String n = d.getName();
                    if (n != null && (n.startsWith("Class Diagram") || n.startsWith("ClassDiagram"))
                            && d.toDiagramElementArray().length == 0) {
                        return d;
                    }
                }
            }
        } catch (Throwable ignored) { }
        return null;
    }
}
