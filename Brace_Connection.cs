using System;
using System.Collections.Generic;
using System.Linq;
using Tekla.Structures.Geometry3d;

public class BeamBraceConnectionDetector
{
    private readonly double _tolerance;
    public static List<CombinedConnectionData> KeyValuePairs = new List<CombinedConnectionData>();

    public BeamBraceConnectionDetector(double tolerance = 1.0)
    {
        _tolerance = tolerance;
    }

    public List<CombinedConnectionData> DetectBeamBraceConnections(List<Design> members)
    {
        var results = new List<CombinedConnectionData>();

        var beams = members.Where(IsBeam).ToList();
        var braces = members.Where(IsBrace).ToList();

        foreach (var beam in beams)
        {
            var connectedBraces = new List<Design>();

            foreach (var brace in braces)
            {
                if (IsBraceConnectedToBeam(brace, beam))
                {
                    connectedBraces.Add(brace);
                }
            }

            // Remove duplicates
            connectedBraces = connectedBraces.Distinct().ToList();

            // 1 Beam + 2 Braces
            if (connectedBraces.Count == 3)
            {
                var relation = Tekla_Auto_Connection_BEAM_2BRACES(
                    beam,
                    connectedBraces);

                if (relation != null)
                    results.Add(relation);
            }

            // 1 Beam + 3 Braces
            if (connectedBraces.Count == 4)
            {
                var relation = Tekla_Auto_Connection_BEAM_3BRACES(
                    beam,
                    connectedBraces);

                if (relation != null)
                    results.Add(relation);
            }
        }

        return results;
    }

    // ----------------------------------------------------
    // GEOMETRY CHECK (CRITICAL FIX – MID SPAN SUPPORT)
    // ----------------------------------------------------

    private bool IsBraceConnectedToBeam(Design brace, Design beam)
    {
        return IsPointOnBeam(brace.Start, beam) ||
               IsPointOnBeam(brace.End, beam);
    }

    private bool IsPointOnBeam(Point point, Design beam)
    {
        var A = beam.Start;
        var B = beam.End;

        Vector AB = new Vector(B.X - A.X, B.Y - A.Y, B.Z - A.Z);
        Vector AP = new Vector(point.X - A.X, point.Y - A.Y, point.Z - A.Z);

        // Check collinearity using cross product
        Vector cross = Vector.Cross(AB, AP);

        if (cross.GetLength() > _tolerance)
            return false;

        // Check projection within segment using dot product
        double dot = Vector.Dot(AP, AB);

        if (dot < -_tolerance)
            return false;

        if (dot > Vector.Dot(AB, AB) + _tolerance)
            return false;

        return true;
    }

    // ----------------------------------------------------
    // TYPE CHECKS
    // ----------------------------------------------------

    private bool IsBeam(Design d)
    {
        return d._beam.Name.Contains("BEAM");
    }

    private bool IsBrace(Design d)
    {
        return d._beam.Name.Contains("BRACE")
               || d._beam.Profile.ProfileString.Contains("L")
               || d._beam.Profile.ProfileString.Contains("WT")
               || d._beam.Profile.ProfileString.Contains("HSS")
               || d._beam.Class == "3";
    }

    // ----------------------------------------------------
    // CONNECTION LOGIC
    // ----------------------------------------------------

    private CombinedConnectionData Tekla_Auto_Connection_BEAM_2BRACES(
       Design beam,
       List<Design> braces)
    {
        if (braces == null || braces.Count < 2)
            return null;

        return BuildResult(
            beam,
            braces[0],
            braces[1],
            null,
            "AUTO",
            "NA",
            141,
            "1 Beam + 2 Braces detected");
    }

    private CombinedConnectionData Tekla_Auto_Connection_BEAM_3BRACES(
     Design beam,
     List<Design> braces)
    {
        if (braces == null || braces.Count < 3)
            return null;

        return BuildResult(
            beam,
            braces[0],
            braces[1],
            braces[2],
            "AUTO",
            "NA",
            146,
            "1 Beam + 3 Braces detected");
    }

    // ----------------------------------------------------
    // RESULT BUILDER
    // ----------------------------------------------------

    private CombinedConnectionData BuildResult(
    Design primary,
    Design brace1,
    Design brace2,
    Design brace3,
    string connectionSide,
    string flwe,
    int connectionNumber,
    string reason)
    {
        var braces = new List<Design> { brace1, brace2, brace3 }
                        .Where(b => b != null)
                        .ToList();

        // Create unique key using GUIDs
        string key = primary.Guid +
                     string.Join("_", braces
                         .Select(b => b.Guid)
                         .OrderBy(g => g));

        //// Prevent duplicate
        //if (KeyValuePairs.Any(x => x.Primary == key))
        //    return null;

        // Store key
        KeyValuePairs.Add(new CombinedConnectionData
        {
            PrimaryBeam = primary,
            BRACE1 = brace1,
            BRACE2 = brace2,
            BRACE3 = brace3,
        });

        return new CombinedConnectionData
        {
            PrimaryBeam = primary,

            BRACE1 = brace1,
            BRACE2 = brace2,
            BRACE3 = brace3,

            PrimaryGuid = primary.Guid,
            AttributeFile = "11",
            ConnectionNumber = connectionNumber,
            connectionsideLeft = connectionSide,
            FlWE = flwe,
            Reason = reason
        };
    }

}