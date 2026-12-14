package com.bookstore.modelgen;

import java.awt.Color;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.nio.file.StandardOpenOption;
import java.util.Iterator;

import com.vp.plugin.ApplicationManager;
import com.vp.plugin.DiagramManager;
import com.vp.plugin.VPPlugin;
import com.vp.plugin.VPPluginCommandLineSupport;
import com.vp.plugin.VPPluginInfo;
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
import com.vp.plugin.model.IPackage;
import com.vp.plugin.model.IProject;
import com.vp.plugin.model.factory.IModelElementFactory;

public class VariantPlugin implements VPPlugin, VPPluginCommandLineSupport {
    private final StringBuilder log = new StringBuilder();

    private static void fill(IShapeUIModel shape, Color color) {
        IShapeUIModelFillColor fc = shape.getFillColor();
        fc.setType(IFillColor.TYPE_SOLID, true);
        fc.setColor1(color, true);
        fc.setColor2(color, true);
        fc.setTransparency(IFillColor.OPAQUE, true);
        fc.applySetting();
    }

    private IClass makeClass(IModelElementFactory f, IPackage pkg, String name, int attrs) {
        IClass c = f.createClass();
        c.setName(name);
        if (pkg != null) pkg.addChild(c);
        for (int i = 0; i < attrs; i++) {
            IAttribute a = c.createAttribute();
            a.setName("Attr" + i);
            a.setType("string");
            a.setVisibility(IAttribute.VISIBILITY_PUBLIC);
        }
        return c;
    }

    private IClassUIModel shape(DiagramManager dm, IDiagramUIModel d, IClass c,
                                int x, int y, int w, int h, IPackageUIModel ps,
                                boolean reset, boolean normalLook) {
        IClassUIModel s = (IClassUIModel) dm.createDiagramElement(d, c);
        s.setBounds(x, y, w, h);
        fill(s, new Color(0xFF, 0xF2, 0xCC));
        if (normalLook) {
            try { s.setOverrideAppearanceWithStereotypeIcon(false); } catch (Throwable ignored) { }
            try { s.setDisplayStereotypeIcon(false); } catch (Throwable ignored) { }
        }
        if (ps != null) ps.addChild(s);
        if (reset) s.setRequestResetCaption(true);
        return s;
    }

    private void rebuild(IAssociationUIModel c) {
        try { c.setRequestRebuild(true); } catch (Throwable ignored) { }
        try { c.setRequestRebuildFromEnd(true); } catch (Throwable ignored) { }
        try { c.setRequestRebuildToEnd(true); } catch (Throwable ignored) { }
        try { c.setRequestResetCaption(true); } catch (Throwable ignored) { }
    }

    @Override
    public void loaded(VPPluginInfo info) { }

    @Override
    public void unloaded() { }

    @Override
    public void invoke(String[] args) {
        try {
            IProject project = ApplicationManager.instance().getProjectManager().getProject();
            IDiagramUIModel d = null;
            Iterator<?> it = project.diagramIterator();
            while (it.hasNext()) {
                Object o = it.next();
                if (o instanceof IDiagramUIModel) {
                    IDiagramUIModel x = (IDiagramUIModel) o;
                    if (x.toDiagramElementArray().length == 0) { d = x; break; }
                }
            }
            if (d == null) d = ApplicationManager.instance().getDiagramManager()
                    .createDiagram(DiagramManager.DIAGRAM_TYPE_CLASS_DIAGRAM);
            d.setName("Variant Test");
            IModelElementFactory f = IModelElementFactory.instance();
            DiagramManager dm = ApplicationManager.instance().getDiagramManager();

            IPackage pkg = f.createPackage();
            pkg.setName("Variants");
            IPackageUIModel ps = (IPackageUIModel) dm.createDiagramElement(d, pkg);
            ps.setBounds(20, 20, 1600, 900);
            fill(ps, new Color(0xF7, 0xF7, 0xF7));

            IClass a = makeClass(f, pkg, "Alpha", 3);
            IClass b = makeClass(f, pkg, "Beta", 2);
            IClass e = makeClass(f, pkg, "Season", 0);
            e.addStereotype("enumeration");
            for (String lit : new String[] { "SPRING", "SUMMER", "WINTER" }) {
                IEnumerationLiteral el = f.createEnumerationLiteral();
                el.setName(lit);
                e.addEnumerationLiteral(el);
            }
            IClass g = makeClass(f, pkg, "EntityThing", 2);
            g.addStereotype("entity");

            IClassUIModel sa = shape(dm, d, a, 60, 90, 320, 190, ps, true, false);
            IClassUIModel sb = shape(dm, d, b, 620, 90, 320, 160, ps, true, false);
            IClassUIModel se = shape(dm, d, e, 1160, 90, 320, 220, ps, true, true);
            IClassUIModel sg = shape(dm, d, g, 60, 420, 320, 160, ps, true, true);

            IAssociation assoc = f.createAssociation();
            assoc.setName("has");
            assoc.setFrom(a);
            assoc.setTo(b);
            IAssociationEnd fe = (IAssociationEnd) assoc.getFromEnd();
            IAssociationEnd te = (IAssociationEnd) assoc.getToEnd();
            fe.setMultiplicity("1");
            te.setMultiplicity("0..*");
            IAssociationUIModel c1 = (IAssociationUIModel) dm.createConnector(d, assoc, sa, sb, null);
            rebuild(c1);

            IAssociation assoc2 = f.createAssociation();
            assoc2.setFrom(a);
            assoc2.setTo(e);
            IAssociationEnd fe2 = (IAssociationEnd) assoc2.getFromEnd();
            IAssociationEnd te2 = (IAssociationEnd) assoc2.getToEnd();
            fe2.setMultiplicity("1");
            te2.setMultiplicity("0..1");
            IAssociationUIModel c2 = (IAssociationUIModel) dm.createConnector(d, assoc2, sa, se, null);
            rebuild(c2);

            IDependency dep = f.createDependency();
            dep.setFrom(b);
            dep.setTo(g);
            IDependencyUIModel c3 = (IDependencyUIModel) dm.createConnector(d, dep, sb, sg, null);
            try { c3.setRequestRebuild(true); } catch (Throwable ignored) { }
            try { c3.setRequestRebuildFromEnd(true); } catch (Throwable ignored) { }
            try { c3.setRequestRebuildToEnd(true); } catch (Throwable ignored) { }
            try { c3.setRequestResetCaption(true); } catch (Throwable ignored) { }

            ApplicationManager.instance().getProjectManager().saveProject();
            log.append("variant2 saved\n");
        } catch (Throwable t) {
            log.append("ERR ").append(t).append("\n");
            for (StackTraceElement e : t.getStackTrace()) log.append("  ").append(e).append("\n");
        } finally {
            try {
                Files.write(Paths.get("C:/UserHome/Project/C#Winform/website_BanSach/build/variant_log.txt"),
                        log.toString().getBytes("UTF-8"), StandardOpenOption.CREATE,
                        StandardOpenOption.TRUNCATE_EXISTING);
            } catch (Exception ignored) { }
        }
    }
}
