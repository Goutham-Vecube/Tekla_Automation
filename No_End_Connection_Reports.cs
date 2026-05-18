using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using Trimble.Remoting.Channels;

public class EndConnectionDetector
{
    private static double _tolerance = 304.8; // default 1 ft in mm
    private static string  message = string.Empty; // default 1 ft in mm

    public string Name { get; set; }
    public string Guid { get; set; }
    public string Profile { get; set; }
    public string CSM { get; set; } // Connection Side Missing
    public string Remarks { get; set; }

    // Constructor to set tolerance
    public EndConnectionDetector(double tolerance = 304.8)
    {
        _tolerance = tolerance;
    }

    public EndConnectionDetector() { }

    private static (bool StartConnected, bool EndConnected) CheckConnections(Part part)
    {
        if (part == null)
            return (false, false);

        ArrayList centerLine = part.GetCenterLine(false);
        if (centerLine == null || centerLine.Count < 2)
            return (false, false);

        Point startPoint = centerLine[0] as Point;
        Point endPoint = centerLine[centerLine.Count - 1] as Point;

        bool startConnected = false;
        bool endConnected = false;

        ModelObjectEnumerator components = part.GetComponents();

        while (components.MoveNext())
        {
            if (components.Current is Connection connection)
            {
                CoordinateSystem cs = connection.GetCoordinateSystem();
                Point origin = cs.Origin;

                if (!startConnected && Distance(origin, startPoint) <= _tolerance)
                    startConnected = true;

                if (!endConnected && Distance(origin, endPoint) <= _tolerance)
                    endConnected = true;

                if (startConnected && endConnected)
                    break;
            }
        }

        return (startConnected, endConnected);
    }

    private static double Distance(Point p1, Point p2)
    {
        return Math.Sqrt(
            Math.Pow(p1.X - p2.X, 2) +
            Math.Pow(p1.Y - p2.Y, 2) +
            Math.Pow(p1.Z - p2.Z, 2));
    }

    public static ObservableCollection<EndConnectionDetector> ExtractSelectedBeams(bool scanSelection)
    {
        var progressBar = new Tekla.Structures.Model.Operations.Operation.ProgressBar();
        progressBar.Display(100, "Please wait...", "Member Processing...", "Cancel", "Processing...");

        var beamList = new ObservableCollection<EndConnectionDetector>();
        ModelObjectEnumerator objectEnumerator;

        if (scanSelection)
        {
            var selector = new Tekla.Structures.Model.UI.ModelObjectSelector();
            objectEnumerator = selector.GetSelectedObjects();
        }
        else
        {
            objectEnumerator = new Model().GetModelObjectSelector()
                .GetAllObjectsWithType(ModelObject.ModelObjectEnum.BEAM);
        }

        int total = objectEnumerator.GetSize();
        int i = 0;

        while (objectEnumerator.MoveNext())
        {
            i++;

            if (i % 10 == 0)
            {
                if (progressBar.Canceled())
                {
                    progressBar.Close();
                    break;
                }
                progressBar.SetProgress(i.ToString(), 100 * i / total);
            }

            if (objectEnumerator.Current is Beam beam)
            {
                var status = CheckConnections(beam);

                if(!IsBeam(beam.Name))
                {
                    continue;
                }
                    
                if (!status.StartConnected || !status.EndConnected)
                {
                    var report = new EndConnectionDetector
                    {
                        Name = beam.Name,
                        Profile = beam.Profile.ProfileString,
                        Guid = beam.GetGUID()
                    };

                    // Determine missing connection side
                    if (!status.StartConnected && !status.EndConnected)
                    {
                        report.CSM = "Both Ends Missing";
                        report.Remarks = "No connections at both ends";
                    }
                    else if (!status.StartConnected)
                    {
                        report.CSM = "Start End Missing";
                        report.Remarks = "Left/start end not connected";
                    }
                    else
                    {
                        report.CSM = "End Missing";
                        report.Remarks = "Right/end not connected";
                    }

                    beamList.Add(report);
                }
            }
        }

        progressBar.Close();

        return beamList;
    }

    public static void ExportEndConnectionReport(
    IEnumerable<EndConnectionDetector> data,
    string filePath)
    {
        try
        {
            using (var writer = new StreamWriter(filePath))
            {
                // Header (same format as your existing report)
                string header =
                    "SL.NO".PadRight(6) + "," +
                    "Name".PadRight(20) + "," +
                    "Profile".PadRight(20) + "," +
                    "GUID".PadRight(45) + "," +
                    "Connecting_side".PadRight(20) + "," +
                    "Remarks".PadRight(20);

                writer.WriteLine("End Connection Error Report");
                writer.WriteLine(header);
                writer.WriteLine(new string('-', header.Length));

                int serialNo = 1;

                foreach (var item in data)
                {
                    writer.WriteLine(
                        $"{serialNo.ToString().PadRight(6)}," +
                        $"{item.Name.PadRight(20)}," +
                        $"{item.Profile.PadRight(20)}," +
                        $"{("GUID: " + item.Guid).PadRight(45)}," +
                        $"{item.CSM.PadRight(20)}," +                // Missing side
                        $"{item.Remarks.PadRight(20)}"
                    );

                    writer.WriteLine(); // spacing like your original format
                    serialNo++;
                }
            }
        }
        catch (Exception ex)
        {
           message = ex.Message;
        }
    }

    private static bool IsBeam(string Name)
    {
        return Name != null && Name.Contains("BEAM") || Name.Contains("GIRT") || Name.Contains("Beam") || Name.Contains("COLUMN");
    }
}