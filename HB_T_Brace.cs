using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using Tekla_Auto_Connection;

public class BeamBraceConnectionDetector
{
    private const double TOL = 3.175;

    public static ObservableCollection<CombinedConnectionData> KeyValuePairs
        = new ObservableCollection<CombinedConnectionData>();

    public ObservableCollection<CombinedConnectionData> results
        = new ObservableCollection<CombinedConnectionData>();

    // MAIN ENTRY
    public ObservableCollection<CombinedConnectionData> CompareBeams(
    ObservableCollection<Design> designs)
    {
        results.Clear();

        var validMembers = designs
            .Where(d => d != null)
            .Where(d => !CombinedConnectionData_Mapping.IsColumn(d))
            .ToList();

        // All beams
        var beams = validMembers
            .Where(IsBeam)
            .ToList();

        // All braces
        var allBraces = validMembers
            .Where(IsBrace)
            .ToList();

        foreach (var beam in beams)
        {
            var connectedBraces = allBraces
                .Where(b => b.Guid != beam.Guid)
                .Where(b => IsConnectedToBeam(beam, b))
                .ToList();

            // Need at least 3 braces
            if (connectedBraces.Count < 2)
                continue;

            // Generate all combinations of 3 braces
            var braceGroups = GetCombinations(connectedBraces, 3);

            foreach (var braceGroup in braceGroups)
            {
                if (!TryFindConnectionNode(
                        beam,
                        braceGroup,
                        out Point node,
                        out var matchedBraces))
                {
                    continue;
                }


                var result = BuildResult(
                beam,
                matchedBraces,
                node);

                if (result != null)
                    results.Add(result);
            }

            var braceGroups2 = GetCombinations(connectedBraces, 2);

            foreach (var braceGroup in braceGroups2)
            {
                if (!TryFindConnectionNode(
                        beam,
                        braceGroup,
                        out Point node,
                        out var matchedBraces))
                {
                    continue;
                }

                var result = BuildResult(
                beam,
                matchedBraces,
                node);

                if (result != null)
                    results.Add(result);
            }
        }

        return results;
    }

    public static List<List<Design>> GetCombinations( List<Design> list, int length)
    {
        if (length == 1)
        {
            return list
                .Select(t => new List<Design> { t })
                .ToList();
        }

        return list
            .SelectMany((element, index) =>
                GetCombinations(
                    list.Skip(index + 1).ToList(),
                    length - 1)
                .Select(combo =>
                {
                    combo.Insert(0, element);
                    return combo;
                }))
            .ToList();
    }

    private bool IsConnectedToBeam(Design beam, Design brace)
    {
        if (beam == null || brace == null)
            return false;

        return
            IsSamePoint(beam._beam.StartPoint, brace._beam.StartPoint) ||
            IsSamePoint(beam._beam.StartPoint, brace._beam.EndPoint) ||
            IsSamePoint(beam._beam.EndPoint, brace._beam.StartPoint) ||
            IsSamePoint(beam._beam.EndPoint, brace._beam.EndPoint);
    }

    #region Data checking
    private bool TryFindConnectionNode(Design beam,List<Design> braces,out Point node,out List<Design> connectedBraces)
    {
        node = null;
        connectedBraces = new List<Design>();

        if (beam == null || braces == null || braces.Count < 2 || braces.Count > 3)
            return false;


        // intersection filter
        if (!Check_intersection(beam._beam, braces[0]._beam))
            return false;

        // intersection filter
        if (!Check_intersection(beam._beam, braces[1]._beam))
            return false;

        Beam _beam = beam._beam;
        var _beam_start = _beam.StartPoint;
        var _beam_end = _beam.EndPoint;

        Beam x = braces[0]._beam;
        Beam Y = braces[1]._beam;

        //Points
        var _beam_points = Math.Abs(_beam_start.X - _beam_end.X) < TOL;
        //var Y = Math.Abs(primary.End.X - secondaryLeft.End.X) < TOL;

        if (braces.Count == 2)
        {
            string connectionside = string.Empty;
            if (Checkcase1(x, Y, null, _beam, ref connectionside))
            {
                node = connectionside == "Start" ? _beam.StartPoint : _beam.EndPoint;
                connectedBraces.Add(braces[0]);
                connectedBraces.Add(braces[1]);
                return true;
            }
            else if (Checkcase2(x, Y, null, _beam, ref connectionside))
            {
                node = connectionside == "Start" ? _beam.StartPoint : _beam.EndPoint;
                connectedBraces.Add(braces[0]);
                connectedBraces.Add(braces[1]);
                return true;
            }

        }
        else if (braces.Count == 3)
        {
            // intersection filter
            if (!Check_intersection(beam._beam, braces[2]._beam))
                return false;

            Beam Z = braces[2]._beam;

            string connectionside = string.Empty;
            if(Checkcase1(x,Y,Z, _beam, ref connectionside))
            {
                node = connectionside == "Start" ? _beam.StartPoint: _beam.EndPoint;
                connectedBraces.Add(braces[0]);
                connectedBraces.Add(braces[1]);
                connectedBraces.Add(braces[2]);
                return true;
            }
            else if (Checkcase2(x, Y, Z, _beam, ref connectionside))
            {
                node = connectionside == "Start" ? _beam.StartPoint : _beam.EndPoint;
                connectedBraces.Add(braces[0]);
                connectedBraces.Add(braces[1]);
                connectedBraces.Add(braces[2]);
                return true;
            }
        }
        return false;
    }

    public static bool Check_intersection(Beam primary, Beam secondary)
    {
        var Ast = new LineSegment(secondary.StartPoint, secondary.EndPoint);

        var Widthintersectingleft = primary.GetSolid().Intersect(Ast);

        if (Widthintersectingleft.Count == 0)
        {
            return false;

        }

        return true;
    }

    private bool IsPointOnBeam(Point pt, Beam beam,double tol)
    {
        double minX = Math.Min(
            beam.StartPoint.X,
            beam.EndPoint.X);

        double maxX = Math.Max(
            beam.StartPoint.X,
            beam.EndPoint.X);

        double minY = Math.Min(
            beam.StartPoint.Y,
            beam.EndPoint.Y);

        double maxY = Math.Max(
            beam.StartPoint.Y,
            beam.EndPoint.Y);

        return
            pt.X >= minX - tol &&
            pt.X <= maxX + tol &&
            pt.Y >= minY - tol &&
            pt.Y <= maxY + tol;
    }

    private bool SameX(Beam b1, Beam b2, Beam b3 = null, Beam primary = null)
    {
        //{(3048.000, 4572.000, 0.000)}  {(3048.000, 9144.000, 0.000)} Primary1
        //{(0.000, 4572.000, 0.000)}     {(0.000, 9144.000, 0.000)} Primary2

        //{(0.000, 6858.000, 0)} {(3048.000, 4572.000, 0)} Brace1
        //{(0.000, 6858.000, 0)}  {(3048.000, 9144.000, 0)} Brace2
        //{(0.000, 6858.000, 0)} {(3048.000, 6858.000,0)} Brace3



        //{(3048.000, 6858.000, -76.200)}  {(6096.000, 6858.000, -76.200)}
        //{(3048.000, 4572.000, -76.200)}  {(6096.000, 6858.000, -76.200)}
        //{(3048.000, 9144.000, -76.200)}  {(6096.000, 6858.000, -76.200)}

        //{(3048.000, 4572.000, 0.000)} {(3048.000, 9144.000, 0.000)} Primary1
        //{(6096.000, 9144.000, 0.000)}  {(6096.000, 4572.000, 0.000)} Primary2

        #region BEAM
        var b = primary.GetGUID();
        double primaryx1 = primary.StartPoint.X.Roundoff(true);
        double primaryxy1 = primary.StartPoint.Y.Roundoff(true);
        double primaryy1 = primary.EndPoint.X.Roundoff(true);
        double primaryyx1 = primary.EndPoint.Y.Roundoff(true);
        #endregion

        #region First brace
        var g1 = b1.GetGUID(); 
        double x1 = b1.StartPoint.X.Roundoff(true);
        double xy1 = b1.StartPoint.Y.Roundoff(true);
        double y1 = b1.EndPoint.X.Roundoff(true);
        double yx1 = b1.EndPoint.Y.Roundoff(true);
        #endregion

        #region Second brace
        var g2 = b2.GetGUID(); 
        double x2 = b2.StartPoint.X.Roundoff(true);
        double xy2 = b2.StartPoint.Y.Roundoff(true);
        double y2 = b2.EndPoint.X.Roundoff(true);
        double yx2 = b2.EndPoint.Y.Roundoff(true);
        #endregion

        #region Third brace
        var g3 = b3.GetGUID();
        double x3 = 0.0;      
        double xy3 = 0.0;
        double y3 = 0.0;
        double yx3 = 0.0;

        if (b3 != null)
        {
            x3 = b3.StartPoint.X.Roundoff(true);
            xy3 = b3.StartPoint.Y.Roundoff(true);
        }

        if (b3 != null)
        {
            y3 = b3.EndPoint.X.Roundoff(true);
            yx3 = b3.EndPoint.Y.Roundoff(true);
        }
        #endregion

        //var beams = new List<Beam> { b1, b2 };

        //if (b3 != null)
        //    beams.Add(b3);

        //var connected = GetConnectedBeams(primary, beams);

        #region Three brace + one beam geomtery
        double x = primaryx1;
        if (x1 == x && x2 == x && x3 == x && (primaryx1 == x && primaryy1 == x))
        {
            return true;

        }

        x = primaryy1;
        if (y1 == x && y2 == x && y3 == x && (primaryx1 == x && primaryy1 == x))
        {
            return true;

        }
        #endregion

        #region Two brace + one beam geomtery
        if (primaryx1 == primaryy1 &&
            primaryx1 == x1 &&
            primaryx1 == x2 &&
            primaryy1 == x1 &&
            primaryy1 == x2 && b3 == null)
        {
            return true;

        }

        if (primaryx1 == primaryy1 &&
           primaryx1 == y1 &&
           primaryx1 == y2 &&
           primaryy1 == y1 &&
           primaryy1 == y2 && b3 == null)
        {
            return true;

        }
        #endregion

        return false;
    }

    private bool SameY(Beam b1, Beam b2, Beam b3 = null, Beam primary = null)
    {
        #region BEAM
        var b = primary.GetGUID(); //{(12192.000, 9144.000, 0.000)}  {(12192.000, 13716.000, 0.000)}
        double primaryx1 = primary.StartPoint.X.Roundoff(true);//12192 
        double primaryxy1 = primary.StartPoint.Y.Roundoff(true);//11430 13716
        double primaryy1 = primary.EndPoint.X.Roundoff(true);//18288
        double primaryyx1 = primary.EndPoint.Y.Roundoff(true);//11430   13716
        #endregion

        #region First brace
        var g1 = b1.GetGUID(); //{(12192.000, 11430.000, -76.200)}  {(15240.000, 9144.000, -76.200)}
        double x1 = b1.StartPoint.X.Roundoff(true);//15240
        double xy1 = b1.StartPoint.Y.Roundoff(true);//11430 9144
        double y1 = b1.EndPoint.X.Roundoff(true);//15240 
        double yx1 = b1.EndPoint.Y.Roundoff(true);//13716 11430
        #endregion

        #region Second brace
        var g2 = b2.GetGUID(); //{(12192.000, 11430.000, -76.200)}  {(15240.000, 13716.000, -76.200)}
        double x2 = b2.StartPoint.X.Roundoff(true);//15240 
        double xy2 = b2.StartPoint.Y.Roundoff(true);//13716 9144
        double y2 = b2.EndPoint.X.Roundoff(true);//18288 
        double yx2 = b2.EndPoint.Y.Roundoff(true);//11430
        #endregion

        #region Third brace
        var g3 = b3.GetGUID();
        double x3 = 0.0;//12192
        double xy3 = 0.0;//11430
        double y3 = 0.0;//15240
        double yx3 = 0.0;//13716 9144

        if (b3 != null)
        {
            x3 = b3.StartPoint.X.Roundoff(true);
            xy3 = b3.StartPoint.Y.Roundoff(true);
        }

        if (b3 != null)
        {
            y3 = b3.EndPoint.X.Roundoff(true);
            yx3 = b3.EndPoint.Y.Roundoff(true);
        }
        #endregion

        #region Three brace + one beam geomtery
        if (primaryxy1 == primaryyx1 &&
            y3 == y1 && y1 == x2 &&
            primaryxy1 == yx3 &&
            primaryxy1 == yx1 &&
            primaryxy1 == xy2 &&
            primaryyx1 == yx3 &&
            primaryyx1 == yx1 &&
            primaryyx1 == xy2)
        {
            return true;

        }

    


        if (primaryxy1 == primaryyx1 &&
            y3 == y1 && y1 == x2 &&
            primaryxy1 == yx3 &&
            primaryxy1 == xy1 &&
            primaryxy1 == xy2 &&
            primaryyx1 == yx3 &&
            primaryyx1 == xy1 &&
            primaryyx1 == xy2)
        {
            return true;

        }
        #endregion

        #region Two brace + one beam geomtery 
        if (primaryxy1 == primaryyx1 &&
             x1 == y2 &&
             primaryxy1 == xy1 &&
             primaryxy1 == yx2 &&
             primaryyx1 == xy1 &&
             primaryyx1 == yx2)
         {
            return true;

         }


        #endregion

        return false;
    }

    private bool Checkcase1(Beam x,Beam y,Beam z,Beam beam,ref string connectionSide)
    {
        connectionSide = string.Empty;

        Beam[] beams = z != null
                  ? new[] { x, y, z }
                  : new[] { x, y };

        // Get relations (safe for 2 or 3 braces)
        var rels = beams
            .Select(b => GetRelation(beam, b))
            .ToList();


        // Count angled relations
        int angledCount = rels.Count(r => r == "ANGLED");
        int PERPENDICULARcount = rels.Count(r => r == "PERPENDICULAR");
        int PARALLELCount = rels.Count(r => r == "PARALLEL");

        if(beams.Count() == 2)
        {
            if(angledCount != 2)
            {
                return false;
            }
        }
        else if (beams.Count() == 3)
        {
            if (PERPENDICULARcount != 1 && angledCount != 2)
            {
                return false;
            }
        }
        else
        {
            return false;
        }
        // Avoid recalculating multiple times
        if (!SameX(x, y, z, beam))
            return false;

        foreach (var b in beams)
        {
            if (IsPointOnBeam(b.StartPoint, beam, TOL))
            {
                connectionSide = "Start";
                return true;
            }

            if (IsPointOnBeam(b.EndPoint, beam, TOL))
            {
                connectionSide = "End";
                return true;
            }
        }

        return false;
    }

    private bool Checkcase2(Beam x, Beam y, Beam z, Beam beam, ref string connectionSide)
    {
        connectionSide = string.Empty;
        Beam[] beams = z != null
          ? new[] { x, y, z }
          : new[] { x, y };

        // Get relations (safe for 2 or 3 braces)
        var rels = beams
            .Select(b => GetRelation(beam, b))
            .ToList();

        // Count angled relations
        int angledCount = rels.Count(r => r == "ANGLED");
        int PERPENDICULARcount = rels.Count(r => r == "PERPENDICULAR");
        int PARALLELCount = rels.Count(r => r == "PARALLEL");

      
        if (beams.Count() == 2)
        {
            if (angledCount != 2)
            {
                return false;
            }
        }
        else if (beams.Count() == 3)
        {
            if (PERPENDICULARcount != 1 && angledCount != 2)
            {
                return false;
            }
        }
        else
        {
            return false;
        }

        // Avoid recalculating multiple times
        if (!SameY(x, y, z, beam))
            return false;

        foreach (var b in beams)
        {
            if (IsPointOnBeam(b.StartPoint, beam, TOL))
            {
                connectionSide = "Start";
                return true;
            }

            if (IsPointOnBeam(b.EndPoint, beam, TOL))
            {
                connectionSide = "End";
                return true;
            }
        }

        return false;
    }

    private List<(double x, double y)> GetNodes(Beam b)
    {
        return new List<(double, double)>
    {
        (b.StartPoint.X.Roundoff(true), b.StartPoint.Y.Roundoff(true)),
        (b.EndPoint.X.Roundoff(true),   b.EndPoint.Y.Roundoff(true))
    };
    }

    private bool SharesNode(Beam a, Beam b)
    {
        var nodesA = GetNodes(a);
        var nodesB = GetNodes(b);

        foreach (var n1 in nodesA)
        {
            foreach (var n2 in nodesB)
            {
                if (Math.Abs(n1.x - n2.x) < 0.001 &&
                    Math.Abs(n1.y - n2.y) < 0.001)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private List<Beam> GetConnectedBeams(Beam target, List<Beam> allBeams)
    {
        var result = new List<Beam>();

        foreach (var b in allBeams)
        {
            if (b == target)
                continue;

            if (SharesNode(target, b))
            {
                result.Add(b);
            }
        }

        return result;
    }
    #endregion

    #region RESULT BUILDER
    private CombinedConnectionData BuildResult(
     Design beam,
     List<Design> braces,
     Point node)
    {
        Design b0 = braces.ElementAtOrDefault(0);
        Design b1 = braces.ElementAtOrDefault(1);
        Design b2 = braces.ElementAtOrDefault(2);

        return new CombinedConnectionData
        {
            PrimaryBeam = beam,

            SecondaryBeam = b0,
            SecondaryBeamT = b1,
            SecondaryBeamB = b2,

            ProfileA = beam?._beam?.GetProfile(),
            ProfileB = b0?._beam?.GetProfile(),
            ProfileC = b1?._beam?.GetProfile(),
            ProfileD = b2?._beam?.GetProfile(),

            PrimaryGuid = beam?.Guid,
            SecondaryGuid = b0?.Guid,
            SecondaryGuidT = b1?.Guid,
            SecondaryGuidB = b2?.Guid,

            ConnectionNumber = braces.Count == 2 ? 11 : 58,
            FlWE = string.Empty,
            connectionsideLeft = "Brace",

            Reason = $"1 Beam + {braces.Count} Braces detected"
        };
    }

    public static string GetRelation(Beam a, Beam b)
    {
        if(a == null || b == null)
        {
            return "Unknow";
        }

        var v1 = GetDirection(a);
        var v2 = GetDirection(b);
        //var v2 = Normalize(GetDirection(b));

        double dot = v1.Dot(v2).Roundoff(true);
        //double dot = Math.Abs(Dot(v1, v2));

        // Parallel (same or opposite direction)
        if (dot > 0.95)
            return "PARALLEL";

        // Perpendicular (90 degree)
        if (dot == 0)
            return "PERPENDICULAR";

        return "ANGLED";
    }

    private static Vector GetDirection(Beam d)
    {
        // Assuming 'myBeam' is an existing Beam object
        Point start = d.StartPoint;
        Point end = d.EndPoint;

        // Create a vector representing the beam's direction and length
        Vector beamVector = new Vector(end.X - start.X, end.Y - start.Y, end.Z - start.Z);

        // Normalize to get just the direction (unit vector)
        Vector direction = beamVector.GetNormal();

        return direction;
    }

    private bool IsValidConfiguration(string rel1, string rel2, string rel3)
    {
        // Reject invalid or noisy geometry early
        if (rel1 == "ANGLED" && rel2 == "ANGLED" && rel3 == "ANGLED")
            return false;

        if (rel1 == "PERPENDICULAR" &&
            rel2 == "ANGLED" &&
            rel3 == "ANGLED" || 

            rel1 == "ANGLED" &&
            rel2 == "PERPENDICULAR" &&
            rel3 == "ANGLED" || 

            rel1 == "ANGLED" &&
            rel2 == "ANGLED" &&
            rel3 == "PERPENDICULAR")
            return true;

        if (rel1 == "PARALLEL" &&
           rel2 == "ANGLED" &&
           rel3 == "ANGLED" ||
           
           rel1 == "ANGLED" &&
           rel2 == "PARALLEL" &&
           rel3 == "ANGLED" || 
           
           rel1 == "ANGLED" &&
           rel2 == "ANGLED" &&
           rel3 == "PARALLEL")
            return true;

        return false;
    }
    #endregion

    #region HELPERS
    private bool IsSamePoint(Point p1, Point p2)
    {
        return Math.Abs(p1.X - p2.X) < TOL ||
               Math.Abs(p1.Y - p2.Y) < TOL;
    }

    private bool IsBeam(Design d)
    {
        return CombinedConnectionData_Mapping.IsBeam(d);
    }

    private bool IsBrace(Design d)
    {
        if (d?._beam == null)
            return false;

        string name = d._beam.Name?.ToUpper() ?? "";
        string profile = d._beam.Profile?.ProfileString?.ToUpper() ?? "";

        return name.Contains("BRACE")
            || name.Contains("BR")
            || profile.Contains("L")
            || profile.Contains("WT")
            || profile.Contains("HSS");
    }
    #endregion
}