using DocumentFormat.OpenXml.Bibliography;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Tekla.Common.Geometry.Shapes.OpenCascade;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using static Tekla_Auto_Connection.Three_Beam_Junction;

namespace Tekla_Auto_Connection
{
    internal class Three_Beam_Junction
    {
        public ObservableCollection<CombinedConnectionData> results = new ObservableCollection<CombinedConnectionData>();
        public static ObservableCollection<CombinedConnectionData> KeyValuePairs = new ObservableCollection<CombinedConnectionData>();


        private const double TOL = 3.175;

        public ObservableCollection<CombinedConnectionData> CompareBeams(
            ObservableCollection<Design> designs)
        {
            results.Clear();

            if (designs == null || designs.Count == 0)
                return results;

            var progressBar =
                new Tekla.Structures.Model.Operations.Operation.ProgressBar();

            progressBar.Display(
                100,
                "Please wait...",
                "Connection Mapping three beam",
                "Cancel",
                "Processing...");

            progressBar.SetProgress("0", 0);

            // Split once
            var beams = designs
                .Where(IsBeam)
                .ToList();

            var columns = designs
                .Where(IsColumn)
                .ToList();

            int totalSteps =
                beams.Count + columns.Count;

            int currentStep = 0;

            #region 1 Column + 2 Beams

            foreach (var column in columns)
            {
                // Find all beams connected to this column
                var connectedBeams = beams
                    .Where(b => b.Guid != column.Guid)
                    .Where(b => IsConnected(b, column))
                    .ToList();

                // Need minimum 2 beams
                if (connectedBeams.Count >= 2)
                {
                    var combinations =
                        GetCombinations(connectedBeams, 2);

                    foreach (var combo in combinations)
                    {
                        var members = new List<Design>
                {
                    column
                };

                        members.AddRange(combo);

                        ProcessCombination(members);
                    }
                }

                currentStep++;
                UpdateProgress(progressBar, currentStep, totalSteps);
            }

            #endregion

            #region 3 Beams

            foreach (var beam in beams)
            {
                // Find connected beams
                var connectedBeams = beams
                    .Where(b => b.Guid != beam.Guid)
                    .Where(b => IsConnected(beam, b))
                    .ToList();

                // Need minimum 2 connected beams
                if (connectedBeams.Count >= 2)
                {
                    var combinations =
                        GetCombinations(connectedBeams, 2);

                    foreach (var combo in combinations)
                    {
                        var members = new List<Design>
                {
                    beam
                };

                        members.AddRange(combo);

                        // Avoid duplicate groups
                        var distinctMembers = members
                            .GroupBy(x => x.Guid)
                            .Select(x => x.First())
                            .ToList();

                        if (distinctMembers.Count == 3)
                        {
                            ProcessCombination(distinctMembers);
                        }
                    }
                }

                currentStep++;
                UpdateProgress(progressBar, currentStep, totalSteps);
            }

            #endregion

            progressBar.Close();

            return results;
        }

        private void ProcessCombination(List<Design> members)
        {
            if (members == null || members.Count != 3)
                return;

            var columns = members
                .Where(IsColumn)
                .ToList();

            var beamMembers = members
                .Where(IsBeam)
                .ToList();

            int columnCount = columns.Count;
            int beamCount = beamMembers.Count;

            #region 1 Column + 2 Beams

            if (columnCount == 1 && beamCount == 2)
            {
                var column = columns[0];

                var beam1 = beamMembers[0];
                var beam2 = beamMembers[1];

                // Fast intersection validation
                bool beam1Intersect =
                    CombinedConnectionData_Mapping.Check_intersection(
                        column._beam,
                        beam1._beam);

                if (!beam1Intersect)
                    return;

                bool beam2Intersect =
                    CombinedConnectionData_Mapping.Check_intersection(
                        column._beam,
                        beam2._beam);

                if (!beam2Intersect)
                    return;

                // Skip HSS columns early
                if (column.Profile.Contains("HSS"))
                    return;

                // Relation check
                string relation =
                    GetRelation(beam1, beam2);

                if (relation != "PARALLEL")
                    return;

                // Coordinates
                double beam1StartX =
                    beam1.Start.X.Roundoff(true);

                double beam1EndX =
                    beam1.End.X.Roundoff(true);

                double beam2StartX =
                    beam2.Start.X.Roundoff(true);

                double beam2EndX =
                    beam2.End.X.Roundoff(true);

      
                bool condition1 =
                    Math.Abs(beam1EndX - beam2StartX) < 3.175;

                bool condition2 =
                    Math.Abs(beam1StartX - beam2EndX) < 3.175;

                bool condition3 = false;
                bool condition4 = false;

                string leftConnection = string.Empty;
                string rightConnection = string.Empty;

                if (condition1)
                {
                    leftConnection = "Start";
                    rightConnection = "End";

                    condition3 = Math.Abs(beam1.End.Z.Roundoff(true) - beam2.Start.Z.Roundoff(true)) < 3.175;
                    condition4 = Math.Abs(beam1.Start.Z.Roundoff(true) - beam2.End.Z.Roundoff(true)) < 3.175;

                    if (!(condition3 || condition4))
                    {
                        return;
                    }
                }
                else if (condition2)
                {
                    leftConnection = "Start";
                    rightConnection = "End";

                    condition3 = Math.Abs(beam1.End.Z.Roundoff(true) - beam2.Start.Z.Roundoff(true)) < 3.175;
                    condition4 = Math.Abs(beam1.Start.Z.Roundoff(true) - beam2.End.Z.Roundoff(true)) < 3.175;

                    if (!(condition3 || condition3))
                    {
                        return;
                    }
                }
                else
                {
                    return;
                }



                if (!Get_Parrellel(beam1,beam2))
                    return;

                Column_Junction(column, beam1, beam2, leftConnection, rightConnection);
            }

            #endregion

            #region 3 Beams

            else if (beamCount == 3)
            {
                BEAM_Junction(
                    beamMembers[0],
                    beamMembers[1],
                    beamMembers[2]);
            }

            #endregion
        }

        private void UpdateProgress(Tekla.Structures.Model.Operations.Operation.ProgressBar progressBar,int progress,int total)
        {
            int percent =
                total > 0
                    ? (int)((double)progress / total * 100)
                    : 100;

            progressBar.SetProgress(
                $"Processing {progress} / {total}",
                percent);
        }

        public static List<List<Design>> GetCombinations(List<Design> list, int length)
        {
            var result = new List<List<Design>>();

            if (list == null || list.Count < length || length <= 0)
                return result;

            GenerateCombination(
                list,
                length,
                0,
                new List<Design>(),
                result);

            return result;
        }

        private static void GenerateCombination(
            List<Design> list,
            int length,
            int start,
            List<Design> current,
            List<List<Design>> result)
        {
            if (current.Count == length)
            {
                result.Add(new List<Design>(current));
                return;
            }

            for (int i = start; i < list.Count; i++)
            {
                current.Add(list[i]);

                GenerateCombination(
                    list,
                    length,
                    i + 1,
                    current,
                    result);

                current.RemoveAt(current.Count - 1);
            }
        }

        private bool IsConnected(Design member1, Design member2)
        {
            if (member1 == null || member2 == null)
                return false;

            // intersection filter
            if (!CombinedConnectionData_Mapping.Check_intersection(member1._beam, member2._beam))
                return false;
           
            return true;
        }

        private void BEAM_Junction(Design a, Design b, Design c)
        {
            // STEP 1: Find common node and extract members
            Point node;

            Design primary;
            Design secondaryLeft;
            Design secondaryRight;

            string leftConnection;
            string rightConnection;

            if (!TryGetCommonNode(
                    a,
                    b,
                    c,
                    out node,
                    out primary,
                    out secondaryLeft,
                    out secondaryRight,
                    out leftConnection,
                    out rightConnection))
            {
                return;
            }

            // STEP 2: Prevent duplicate entries (FAST)
            bool alreadyExists =
                results.Any(r =>
                    r.PrimaryGuid == primary.Guid &&
                    (
                        (
                            r.SecondaryGuid == secondaryLeft.Guid &&
                            r.SecondaryGuidT == secondaryRight.Guid
                        )
                        ||
                        (
                            r.SecondaryGuid == secondaryRight.Guid &&
                            r.SecondaryGuidT == secondaryLeft.Guid
                        )
                    ));

            if (alreadyExists)
            {
                return;
            }
            //Mapping
            if (primary != null && secondaryLeft != null && secondaryRight != null)
            {
                bool intersectsLeft = CombinedConnectionData_Mapping.
                    Check_intersection(primary._beam, secondaryLeft._beam);
                bool intersectsRight = CombinedConnectionData_Mapping.
                    Check_intersection(primary._beam, secondaryRight._beam);

                if (!intersectsLeft || !intersectsRight)
                    return;

                if (CombinedConnectionData_Mapping.
                    Check_Exact_Intersecting(primary._beam, secondaryLeft._beam) &&
                    CombinedConnectionData_Mapping.
                    Check_Exact_Intersecting(primary._beam, secondaryRight._beam))
                {
                    return;
                }

                var resultLeft = BuildResult(primary, secondaryLeft, secondaryRight,
                        leftConnection, rightConnection, "WEB", 143, "Orientation", "Beam-Beam-Clip");

                results.Add(resultLeft);
            }
        }

        private void Column_Junction(Design primary, Design secondaryLeft, Design secondaryRight, string leftConnection, string rightConnection)
        {
            //Mapping
            if (primary != null && secondaryLeft != null && secondaryRight != null)
            {
                bool intersectsLeft = CombinedConnectionData_Mapping.
                    Check_intersection(primary._beam, secondaryLeft._beam);
                bool intersectsRight = CombinedConnectionData_Mapping.
                    Check_intersection(primary._beam, secondaryRight._beam);

                if (!intersectsLeft || !intersectsRight)
                    return;


                var resultLeft = BuildResult(primary, secondaryLeft, secondaryRight,
                        leftConnection, rightConnection, "WEB", 143, "Orientation", "Beam-Column-Clip");

                results.Add(resultLeft);
            }
        }

        private bool Get_Parrellel(Design leftbeam, Design rightbeam)
        {
            var v1 = Normalize(GetDirection(leftbeam));
            var v2 = Normalize(GetDirection(rightbeam));

            Vector cross = Cross(v1, v2);

            //cd20ee35-06f2-4d20-9d16-143d944485e3
            //014e3769-db2b-4c0f-a8e6-3fcd93cc6b56

            double magnitude =
                Math.Sqrt(cross.X * cross.X +
                          cross.Y * cross.Y +
                          cross.Z * cross.Z);

            // Parallel vectors have near-zero cross product magnitude
            return magnitude < 0.05;
        }

        private static Vector Cross(Vector a, Vector b) { return a.Cross(b); }

        // GEOMETRY HELPERS
        private bool TryGetCommonNode(
    Design a, Design b, Design c,
    out Point node,
    out Design primary,
    out Design secondaryLeft,
    out Design secondaryRight,
    out string leftConnection,
    out string rightConnection)
        {
            node = null;
            primary = null;
            secondaryLeft = null;
            secondaryRight = null;
            leftConnection = string.Empty;
            rightConnection = string.Empty;

            if (a.Guid == b.Guid || a.Guid == c.Guid || b.Guid == c.Guid)
                return false;

            string relAB = GetRelation(a, b);
            string relBC = GetRelation(b, c);
            string relAC = GetRelation(a, c);

            if (relBC == "PARALLEL" && relAC == "PARALLEL" ||
                relBC == "PERPENDICULAR" && relAC == "PERPENDICULAR")
            {
                primary = c;
                secondaryLeft = a;
                secondaryRight = b;
            }

            if (relBC == "ANGLED" || relAC == "ANGLED")
                return false;

            if (relBC == "PARALLEL" || relAC == "PARALLEL")
                return false;

            if (primary == null)
                return false;

            var AS = primary.Start; //{(270281.470, -88696.800, 37871.400)}
            var AE = primary.End; //{(270281.470, -81457.800, 37871.400)}

            var BS = secondaryRight.Start;//{(258394.270, -86887.050, 38119.050)}
            var BE = secondaryRight.End; //{(270281.470, -86887.050, 37871.400)}


            var CS = secondaryLeft.Start; //{(270281.470, -83267.550, 37871.400)}
            var CE = secondaryLeft.End; //{(282168.670, -83267.550, 37623.750)}

            var X = Math.Abs(primary.Start.X - secondaryRight.Start.X) < TOL;
            var Y = Math.Abs(primary.End.X - secondaryLeft.End.X) < TOL;
            var t = Math.Abs(secondaryLeft.Start.X - secondaryRight.End.X).Roundoff(true);
            var Z = t < TOL;

            if (!X && !Y && Z)
            {
                node = primary.Start;
                leftConnection = "Left";
                rightConnection = "Right";
                return true;
            }

            return false;
        }

        private bool IsColumn(Design d)
        {
            return CombinedConnectionData_Mapping.IsColumn(d);
        }
        private bool IsBeam(Design d)
        {
            return CombinedConnectionData_Mapping.IsBeam(d);
        }
        private CombinedConnectionData BuildResult(
Design primary,
Design secondaryleft,
Design secondaryRight,
string Connectionleftside,
string Connectionrightside,
string FLWE,
int connectionNumber,
string reason,
string Type)
        {
            KeyValuePairs.Add(new CombinedConnectionData {
                PrimaryBeam = primary, SecondaryBeam = secondaryleft, SecondaryBeamT = secondaryRight });

            return new CombinedConnectionData
            {
                PrimaryBeam = primary,
                SecondaryBeam = secondaryleft,
                SecondaryBeamT = secondaryRight,
                PrimaryGuid = primary.Guid,
                SecondaryGuid = secondaryleft.Guid,
                SecondaryGuidT = secondaryRight.Guid,
                AttributeFile = ResolveAttributeFile(connectionNumber),
                ConnectionNumber = connectionNumber,
                connectionsideLeft = Connectionleftside,
                connectionsideRight = Connectionrightside,
                ProfileA = primary._beam.GetProfile(),
                ProfileB = secondaryleft._beam.GetProfile(),
                ProfileC = secondaryRight._beam.GetProfile(),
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

        private static Vector GetDirection(Design d)
        {
            return new Vector(
                d._beam.EndPoint.X - d._beam.StartPoint.X,
                d._beam.EndPoint.Y - d._beam.StartPoint.Y,
                d._beam.EndPoint.Z - d._beam.StartPoint.Z
            );
        }

        private static Vector Normalize(Vector v)
        {
            double length = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
            return new Vector(v.X / length, v.Y / length, v.Z / length);
        }

        private static double Dot(Vector a, Vector b)
        {
            return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        }

        public static string GetRelation(Design a, Design b)
        {
            var v1 = Normalize(GetDirection(a));
            var v2 = Normalize(GetDirection(b));

            double dot = Math.Abs(Dot(v1, v2));

            // Parallel (same or opposite direction)
            if (dot > 0.95)
                return "PARALLEL";

            // Perpendicular (90 degree)
            if (dot < 0.1)
                return "PERPENDICULAR";

            return "ANGLED";
        }

    }
}