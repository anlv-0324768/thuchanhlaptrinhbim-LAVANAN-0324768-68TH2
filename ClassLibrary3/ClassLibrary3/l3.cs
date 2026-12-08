
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.Attributes;
using System.IO;
using System.Linq;

[Transaction(TransactionMode.Manual)]
public class Class1 : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData,
        ref string message, ElementSet elements)
    {
        UIApplication app = commandData.Application;
        UIDocument uidoc = app.ActiveUIDocument;
        Document doc = uidoc.Document;

        
        string path = @"D:\test.txt";
        if (!File.Exists(path))
            File.Create(path).Close();

        app.Application.SharedParametersFilename = path;
        DefinitionFile file = app.Application.OpenSharedParameterFile();

        DefinitionGroup group = file.Groups.get_Item("Data")
            ?? file.Groups.Create("Data");

       
        string[] names =
        {
            "ElementID",
            "Position_X1", "Position_Y1", "Position_Z1",
            "Position_X2", "Position_Y2", "Position_Z2"
        };

        CategorySet categories = app.Application.Create.NewCategorySet();
        categories.Insert(Category.GetCategory(doc, BuiltInCategory.OST_Walls));

        InstanceBinding binding =
            app.Application.Create.NewInstanceBinding(categories);

        var walls = uidoc.Selection.GetElementIds()
            .Select(id => doc.GetElement(id))
            .OfType<Wall>().ToList();

        if (walls.Count == 0)
            return Result.Cancelled;

        using Transaction tx = new Transaction(doc);
        tx.Start("Wall Data");

        
        foreach (string name in names)
        {
            if (walls[0].LookupParameter(name) != null)
                continue;

            Definition definition = group.Definitions.get_Item(name)
                ?? group.Definitions.Create(
                    new ExternalDefinitionCreationOptions(
                        name, SpecTypeId.String.Text));

            if (!doc.ParameterBindings.Insert(
                definition, binding, GroupTypeId.Text))
            {
                tx.RollBack();
                message = "Khong tao duoc " + name;
                return Result.Failed;
            }
        }

        doc.Regenerate();

       // toa do tuong
        foreach (Wall wall in walls)
        {
            if (wall.Location is not LocationCurve lc)
                continue;

            XYZ p1 = lc.Curve.GetEndPoint(0);
            XYZ p2 = lc.Curve.GetEndPoint(1);

            string[] values =
            {
                wall.Id.ToString(),
                p1.X.ToString(),
                p1.Y.ToString(),
                p1.Z.ToString(),
                p2.X.ToString(),
                p2.Y.ToString(),
                p2.Z.ToString()
            };

            for (int i = 0; i < names.Length; i++)
                wall.LookupParameter(names[i]).Set(values[i]);
        }
        
        tx.Commit();
        return Result.Succeeded;
    }
}
