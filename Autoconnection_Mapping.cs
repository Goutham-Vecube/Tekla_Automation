using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using static Tekla.Structures.Filtering.Categories.ComponentFilterExpressions;

namespace Tekla_Auto_Connection
{
    internal class CombinedConnectionData_Mapping
    {
        CombinedConnectionData relation = new CombinedConnectionData();
        public ObservableCollection<CombinedConnectionData> results = new ObservableCollection<CombinedConnectionData>();
        public static ObservableCollection<CombinedConnectionData> KeyValuePairs = new ObservableCollection<CombinedConnectionData>();

        public ObservableCollection<CombinedConnectionData> CompareBeams(
    ObservableCollection<Design> beams)
        {
            var progressBar = new Tekla.Structures.Model.Operations.Operation.ProgressBar();

            int found = 0;
            int progress = 0;

            int totalComparisons = beams.Count * (beams.Count - 1) / 2; //n(n-1)/2

            progressBar.Display(
                100,
                "Please wait...",
                "Connection Mapping for two beam",
                "Cancel",
                "Processing...");

            // start at 0%
            progressBar.SetProgress("0", 0);

            KeyValuePairs.Clear();
            results.Clear();

            for (int i = 0; i < beams.Count; i++)
            {
                for (int j = i + 1; j < beams.Count; j++)
                {
                    progress++;

                    // cancel check
                    if (progressBar.Canceled())
                    {
                        progressBar.Close();
                        return results;
                    }

                    // update progress every iteration
                    int percent = totalComparisons > 0
                        ? (int)((double)progress / totalComparisons * 100)
                        : 100;

                    progressBar.SetProgress(progress.ToString(), percent);

                    Design first = beams[i];
                    Design second = beams[j];
                    CombinedConnectionData relation = null;

                    bool firstIsColumn = IsColumn(first);
                    bool secondIsColumn = IsColumn(second);
                    bool firstIsBeam = IsBeam(first);
                    bool secondIsBeam = IsBeam(second);

                    // skip column-column
                    if (firstIsColumn && secondIsColumn)
                        continue;

                   
                    // COLUMN - BEAM
                    if ((firstIsColumn && secondIsBeam) || (firstIsBeam && secondIsColumn))
                    {
                        Design column = firstIsColumn ? first : second;
                        Design beam = firstIsBeam ? first : second;

                        bool primaryIsHss = column._beam.Profile.ProfileString.Contains("HSS");

                        // intersection filter
                        if (!Check_intersection(first._beam, second._beam))
                            continue;

                        relation = Connection_MAPPING_BEAMTOCOLUMN(column, beam);
                    }
                    // BEAM - BEAM
                    else if (firstIsBeam && secondIsBeam)
                    {
                        Design PRIMARY = first.Length > second.Length ? first : second;
                        Design SECONDARY = first.Length > second.Length ? second : first;

                        // intersection filter
                        if (!Check_intersection(first._beam, second._beam))
                            continue;

                        bool isAnySloped =
     IsMemberSloped(first._beam.StartPoint, first._beam.EndPoint) ||
     IsMemberSloped(second._beam.StartPoint, second._beam.EndPoint);

                        relation = isAnySloped
                            ? Connection_MAPPING_BEAMTOBEAMslope(PRIMARY, SECONDARY)
                            : Connection_MAPPING_BEAMTOBEAM(PRIMARY, SECONDARY);
                    }

                    if (relation != null)
                    {
                        results.Add(relation);
                        found++;
                    }
                }
            }

            progressBar.Close();
            return results;
        }

        private CombinedConnectionData Connection_MAPPING_BEAMTOBEAM(Design a, Design b)
        {
            //Start and End points
            var Astart = a.Start; //{(36188.650, 19970.750, 3378.200)}
            var Aend = a.End; //{(36188.650, 24015.700, 3378.200)}

            var Bstart = b.Start; //{(32391.350, 19970.750, 3378.200)}
            var Bend = b.End; //{(36379.150, 19970.750, 3378.200)}

            //Near or Far
            string position = string.Empty;
            string side = string.Empty;

            if(Check_Exact_Intersecting(a._beam,b._beam))
            {
                return null;
            }
        
            // Determine LEFT / RIGHT based on X
            if (Astart.Y.Roundoff(true) == Bstart.Y.Roundoff(true))
            {
                side = "LEFT/Yellow"; // Yellow
                return BuildResult(a, b, side, "WEB", 146,"Orientation", "Beam-Beam");
            }
            else if (Astart.Y.Roundoff(true) == Bend.Y.Roundoff(true) && 
                Aend.Y.Roundoff(true) == Bend.Y.Roundoff(true) && 
                Aend.Y.Roundoff(true) != Bstart.Y.Roundoff(true))
            {
                side = "RIGHT/Mejantha"; // Magenta
                return BuildResult(a, b, side, "WEB", 146, "Orientation", "Beam-Beam");
            }
            else if (Astart.X.Roundoff(true) == Bstart.X.Roundoff(true) &&
                Aend.X.Roundoff(true) == Bstart.X.Roundoff(true))
            {
                side = "LEFT/Yellow"; // Yellow
                return BuildResult(a, b, side, "WEB", 146, "Orientation", "Beam-Beam");
            }
            else if (Astart.X.Roundoff(true) == Bend.X.Roundoff(true) && Aend.X.Roundoff(true) == Bend.X.Roundoff(true))
            {
                side = "RIGHT/Mejantha"; // Magenta
                return BuildResult(a, b, side, "WEB", 146, "Orientation", "Beam-Beam");
            }
            else
            {
                return null;
            }

        }

        private CombinedConnectionData Connection_MAPPING_BEAMTOBEAMslope(Design a, Design b)
        {
            var Astart = a.Start; 
            var Aend = a.End;

            var Bstart = b.Start;
            var Bend = b.End;

            if (Check_Exact_Intersecting(a._beam, b._beam))
                return null;

            var m1 = MemberInfo.Parse(a.Grid, a.Length);
            var m2 = MemberInfo.Parse(b.Grid, b.Length);

            var result = Decide(m1, m2);

            var PRIMARY = result.Primary;
            var SECONDARY = result.Secondary;

            Design Primary = null;
            Design secondary = null;

            if (PRIMARY.Length == a.Length)
            {
                Primary = a;
                secondary = b;
            }
            else if (PRIMARY.Length == b.Length)
            {
                Primary = b;
                secondary = a;
            }
            else if (SECONDARY.Length == a.Length)
            {
                Primary = a;
                secondary = b;
            }
            else if (SECONDARY.Length == b.Length)
            {
                Primary = b;
                secondary = a;
            }


            string side = string.Empty;

            double startAX = Primary.Start.X.Roundoff(true);
            double startAY = Primary.Start.Y.Roundoff(true);
            double startAZ = Primary.Start.Z.Roundoff(true);
            double EndAX = Primary.End.X.Roundoff(true);
            double EndAY = Primary.End.Y.Roundoff(true);
            double EndAZ = Primary.End.Z.Roundoff(true);

            double startBX = secondary.Start.X.Roundoff(true);
            double startBY = secondary.Start.Y.Roundoff(true);
            double startBZ = secondary.Start.Z.Roundoff(true);
            double EndBX = secondary.End.X.Roundoff(true);
            double EndbY = secondary.End.Y.Roundoff(true);
            double EndBZ = secondary.End.Z.Roundoff(true);

            // Determine LEFT / RIGHT based on X
            if (startAX == startBX &&
                 EndAX == startBX)
            {
                side = "LEFT/Yellow"; // Yellow
                return BuildResult(Primary, secondary, side, "WEB", 146, "Orientation", "Beam-Beam-Slope");
            }
            else if (startAX == EndBX &&
                 EndAX == EndBX)
            {
                side = "Right/Mejantha"; // Yellow
                return BuildResult(Primary, secondary, side, "WEB", 146, "Orientation", "Beam-Beam-Slope");
            }
            if (startAY == startBY &&
                 EndAY == startBY)
            {
                side = "LEFT/Yellow"; // Yellow
                return BuildResult(Primary, secondary, side, "WEB", 146, "Orientation", "Beam-Beam-Slope");
            }
            else if (startAY == EndbY &&
                 EndAY == EndbY)
            {
                side = "Right/Mejantha"; // Yellow
                return BuildResult(Primary, secondary, side, "WEB", 146, "Orientation", "Beam-Beam-Slope");
            }
            else
            {
                side = "Checkpoint"; // Yellow

                if(Primary.Length.Roundoff(true) > secondary.Length.Roundoff(true))
                {
                    return BuildResult(Primary, secondary, side, "WEB", 146, "Orientation", "Beam-Beam-Slope");
                }
                else
                {
                    return BuildResult(secondary, Primary, side, "WEB", 146, "Orientation", "Beam-Beam-Slope");
                }
            }

        }

        private CombinedConnectionData Connection_MAPPING_BEAMTOCOLUMN(Design a, Design b)
        {
            var Astart = a.Start;
            var Aend = a.End; 

            var Bstart = b.Start;
            var Bend = b.End;

            // Determine connection side first
            string orientation = "";
            if (a._beam.Position.Rotation == Position.RotationEnum.TOP)
                orientation = "TOP";
            else if (a._beam.Position.Rotation == Position.RotationEnum.BACK)
                orientation = "BACK";

            string connectionSide = GetBeamColumnConnectionSide(a, b);

            string position = string.Empty;
            string side = string.Empty;

            // Tolerance for floating-point comparison
            const double tol = 1e-3;

            var str = connectionSide == "FLANGE" ? "COLUMN-BEAM-FLANGE" : "COLUMN-BEAM-WEB";

            // Determine LEFT / RIGHT based on X
            if (Math.Abs(Astart.X - Bstart.X) < tol ||
                Math.Abs(Aend.X - Bstart.X) < tol)
            {
                side = "LEFT/Yellow"; // Yellow
                return BuildResult(a, b, side, connectionSide, 146, orientation, str);
            }
            else
            {
                side = "RIGHT/Mejantha"; // Magenta
                return BuildResult(a, b, side, connectionSide, 146, orientation, str);
            }

            //map these into your CombinedConnectionData object
            return null;
        }

        private static string GetBeamColumnConnectionSide(Design column, Design beam)
        {
            // Get the column rotation directly as enum
            Position.RotationEnum rotation = column._beam.Position.Rotation;

            // Get beam start and end points
            var start = beam._beam.StartPoint;
            var end = beam._beam.EndPoint;

            // Calculate beam direction components
            double dx = Math.Abs(end.X - start.X);
            double dy = Math.Abs(end.Y - start.Y);

            const double tolerance = 1e-6;

            // Determine the beam’s main direction
            bool beamAlongX = (dx - dy) > tolerance;
            bool beamAlongY = (dy - dx) > tolerance;

            // Use column rotation to decide connection side
            if (rotation == Position.RotationEnum.TOP)
            {
                // TOP: Beam running along X → FLANGE, along Y → WEB
                if (beamAlongX) return "FLANGE";
                if (beamAlongY) return "WEB";
            }
            else if (rotation == Position.RotationEnum.BACK)
            {
                // BACK: Beam running along X → WEB, along Y → FLANGE
                if (beamAlongX) return "WEB";
                if (beamAlongY) return "FLANGE";
            }

            // Default for diagonal or ambiguous beams
            return "WEB";
        }

        public static bool IsMemberSloped(Point startPoint, Point endPoint, double tolerance = 0.001)
        {
            var dx = endPoint.X - startPoint.X;
            var dy = endPoint.Y - startPoint.Y;
            var dz = endPoint.Z - startPoint.Z;

            // Horizontal length
            var horizontalLength = Math.Sqrt(dx * dx + dy * dy);

            // If dz is significant relative to horizontal → sloped
            return Math.Abs(dz) > tolerance;
        }

        public static bool IsBeam(Design d)
        {
            return d != null && d.Name.Contains("BEAM") || d.Name.Contains("GIRT") ||
                d.Name.Contains("Beam") || d.Name.Contains("GIRDER");
        }

        public static bool IsColumn(Design d)
        {
            return d != null && d.Name.Contains("COLUMN") || d.Name.Contains("POST");
        }

        public static (MemberInfo Primary, MemberInfo Secondary) Decide(MemberInfo a, MemberInfo b)
        {
            // Case 1: single vs range
            if (!a.IsRange && b.IsRange)
                return (a, b);

            if (a.IsRange && !b.IsRange)
                return (b, a);

            // Case 2: both single
            if (!a.IsRange && !b.IsRange)
            {
                return a.Length >= b.Length ? (a, b) : (b, a);
            }

            // Case 3: both range
            return a.Length >= b.Length ? (a, b) : (b, a);
        }

        private CombinedConnectionData BuildResult(
Design primary,
Design secondary,
string Connectionside,
string FLWE,
int connectionNumber,
string reason,
string Type)
        {
            KeyValuePairs.Add(new CombinedConnectionData { PrimaryBeam = primary, SecondaryBeam = secondary });

            return new CombinedConnectionData
            {
                PrimaryBeam = primary,
                SecondaryBeam = secondary,
                PrimaryGuid = primary.Guid,
                SecondaryGuid = secondary.Guid,
                AttributeFile = ResolveAttributeFile(connectionNumber),
                ConnectionNumber = connectionNumber,
                connectionsideLeft = Connectionside,
                ProfileA = primary._beam.GetProfile(),
                ProfileB = secondary._beam.GetProfile(),
                FlWE = FLWE,
                Reason = reason,
                Type = Type
            };
        }

        private string ResolveAttributeFile(int connectionNumber)
        {
            switch (connectionNumber)
            {
                case 141:
                    return "standard.j141";
                case 146:
                    return "standard.j146";
                default:
                    return "standard.j141";
            }
        }

        public static bool Check_intersection(Beam primary, Beam secondary)
        {
            var Ast = new LineSegment(secondary.StartPoint, secondary.EndPoint);

            var Widthintersectingleft = primary.GetSolid().Intersect(Ast);
 
            if (Widthintersectingleft.Count == 0)
            {
                if(Check_intersection_Updated(primary,secondary))
                {
                    return true;
                }
                else
                {
                    return false;
                }
                
            }
                
            return true;
        }

        public static bool Check_intersection_Updated(Beam primary, Beam secondary)
        {
            var lineA = new LineSegment(primary.StartPoint, primary.EndPoint);
            var result = secondary.GetSolid().Intersect(lineA);

            // Case 1: real solid intersection (best case)
            if (result != null && result.Count > 0)
                return true;

            double tol = 1.0;

            // Case 2: endpoint touching (true 3D contact)
            if (IsClose(primary.StartPoint, secondary, tol) ||
                IsClose(primary.EndPoint, secondary, tol) ||
                IsClose(secondary.StartPoint, primary, tol) ||
                IsClose(secondary.EndPoint, primary, tol))
                return true;

            //// Case 3: PLAN (XY) intersection check
            //if (IsPlanIntersecting(primary, secondary))
            //    return true;

            bool sameTop = AreBeamsAtSameTop(primary, secondary);

            if (!sameTop)
                return false;

            return false;
        }

        private static bool IsClose(Point p, Beam beam, double tol)
        {
            var a = beam.StartPoint;
            var b = beam.EndPoint;

            // Vector AB
            var ab = new Vector(b.X - a.X, b.Y - a.Y, b.Z - a.Z);

            // Vector AP
            var ap = new Vector(p.X - a.X, p.Y - a.Y, p.Z - a.Z);

            double abLength = Math.Sqrt(ab.X * ab.X + ab.Y * ab.Y + ab.Z * ab.Z);

            if (abLength < 1e-6)
                return false;

            // Projection factor
            double t = (ab.X * ap.X + ab.Y * ap.Y + ab.Z * ap.Z) / (abLength * abLength);

            // Clamp to segment
            t = Math.Max(0, Math.Min(1, t));

            // Closest point on beam
            var closest = new Point(
                a.X + ab.X * t,
                a.Y + ab.Y * t,
                a.Z + ab.Z * t);

            return Distance(p, closest) < tol;
        }

        private static double Distance(Point p1, Point p2)
        {
            return Math.Sqrt(
                Math.Pow(p1.X - p2.X, 2) +
                Math.Pow(p1.Y - p2.Y, 2) +
                Math.Pow(p1.Z - p2.Z, 2));
        }

        private static bool IsPlanIntersecting(Beam a, Beam b)
        {
            double ax1 = Math.Min(a.StartPoint.X, a.EndPoint.X);
            double ax2 = Math.Max(a.StartPoint.X, a.EndPoint.X);

            double ay1 = Math.Min(a.StartPoint.Y, a.EndPoint.Y);
            double ay2 = Math.Max(a.StartPoint.Y, a.EndPoint.Y);

            double bx1 = Math.Min(b.StartPoint.X, b.EndPoint.X);
            double bx2 = Math.Max(b.StartPoint.X, b.EndPoint.X);

            double by1 = Math.Min(b.StartPoint.Y, b.EndPoint.Y);
            double by2 = Math.Max(b.StartPoint.Y, b.EndPoint.Y);

            bool xOverlap = ax1 <= bx2 && ax2 >= bx1;
            bool yOverlap = ay1 <= by2 && ay2 >= by1;

            return xOverlap && yOverlap;
        }

        public static bool Check_Exact_Intersecting(Beam a, Beam b)
        {
            var Astart = a.StartPoint;
            var Aend = a.EndPoint;

            var Bstart = b.StartPoint;
            var Bend = b.EndPoint;

            double tol = 0.5; // adjust in mm or model units (VERY important in Tekla)

            bool IsSame(Point p1, Point p2)
            {
                double dx = p1.X - p2.X;
                double dy = p1.Y - p2.Y;
                double dz = p1.Z - p2.Z;

                return (dx * dx + dy * dy + dz * dz) <= (tol * tol);
            }

            // Check ALL endpoint combinations in 3D
            bool match1 = IsSame(Aend, Bstart);
            bool match2 = IsSame(Astart, Bend);
            bool match3 = IsSame(Astart, Bstart);
            bool match4 = IsSame(Aend, Bend);

            return match1 || match2 || match3 || match4;
        }

        private static double tolerance = 3.175; // 1/8 inch in mm

        private static bool AreBeamsAtSameTop(Beam beam1, Beam beam2)
        {
            double top1 = GetTopElevation(beam1);
            double top2 = GetTopElevation(beam2);

            return Math.Abs(top1 - top2) <= tolerance;
        }

        private static double GetTopElevation(Beam beam)
        {
            Solid solid = beam.GetSolid();
            return solid.MaximumPoint.Z; // top elevation
        }
    }
}
