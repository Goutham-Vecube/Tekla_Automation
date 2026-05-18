using System;
using System.Collections;
using System.Collections.Generic;
using Tekla.Structures;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;

namespace Tekla_Auto_Connection
{
    public static class IntersectionMapping
    {
        private static Model _model = new Model();

        public static bool InsertConnection(
            CombinedConnectionData data,
            int connectionNumber,
            string attributeFile)
        {
            var connection = new Connection
            {
                Name = $"AutoConnection_{connectionNumber}",
                Number = connectionNumber
            };

            if (!string.IsNullOrEmpty(attributeFile))
            {
                connection.LoadAttributesFromFile(attributeFile);
            }

            // Primary object
            connection.SetPrimaryObject(data.PrimaryBeam._beam);

            // Secondary objects (FIXED)
            var secondaries = new ArrayList();

            if (data.SecondaryBeam?._beam != null)
                secondaries.Add(data.SecondaryBeam._beam);

            if (data.SecondaryBeamT?._beam != null)
                secondaries.Add(data.SecondaryBeamT._beam);

            if (secondaries.Count == 1)
            {
                connection.SetSecondaryObject(secondaries[0] as Beam);
            }
            else if (secondaries.Count > 1)
            {
                connection.SetSecondaryObjects(secondaries);
            }

            if (connection.Insert())
            {
                data.ComponentGuid = connection.Identifier.GUID.ToString();
                return true;
            }
            else
            {
                data.Remark += " (Insertion Failed)";
                return false;
            }
        }

        public static bool Connection_Insert(
    CombinedConnectionData data,
    int connectionNumber,
    string attributeFile,
    out string connection_status,
    ref int insertedCount,
    ref int skippedCount)
        {
            connection_status = string.Empty;

            // Clean attribute file name
            if (!string.IsNullOrWhiteSpace(attributeFile))
                attributeFile = attributeFile.Split(new[] { ".j" }, StringSplitOptions.None)[0];

            try
            {
                Connection connection = new Connection();

                // ---------------- PRIMARY ----------------
                if (data.PrimaryBeam?._beam == null)
                {
                    skippedCount++;
                    connection_status = $"Skipped: Primary beam is null. Inserted: {insertedCount}, Skipped: {skippedCount}.";
                    return false;
                }

                connection.SetPrimaryObject(data.PrimaryBeam._beam);

                // ---------------- SECONDARY ----------------
                var secondaries = new ArrayList();

                if (data.SecondaryBeam?._beam != null)
                    secondaries.Add(data.SecondaryBeam._beam);

                if (data.SecondaryBeamT?._beam != null)
                    secondaries.Add(data.SecondaryBeamT._beam);

                if (secondaries.Count == 1)
                    connection.SetSecondaryObject(secondaries[0] as Beam);
                else if (secondaries.Count > 1)
                    connection.SetSecondaryObjects(secondaries);

                // ---------------- BASIC SETUP ----------------
                connection.PositionType = PositionTypeEnum.COLLISION_PLANE;
                connection.UpVector = new Vector(0, 0, 1);

                connection.Name = connectionNumber != 0
                    ? $"AutoConnection_{connectionNumber}"
                    : "AutoConnection_146";

                connection.Number = connectionNumber;

                // ---------------- INSERT ----------------
                if (!connection.Insert())
                {
                    skippedCount++;
                    connection_status = $"Insert failed. Inserted: {insertedCount}, Skipped: {skippedCount}.";
                    data.Remark += " (Insertion Failed)";
                    return false;
                }

                connection.Select();

                // ---------------- ATTRIBUTE LOAD ----------------
                connection.LoadAttributesFromFile(
                    string.IsNullOrWhiteSpace(attributeFile) ? "standard" : attributeFile
                );

                // ---------------- MODIFY ----------------
                if (!connection.Modify())
                {
                    skippedCount++;
                    connection_status = $"Modify failed. Inserted: {insertedCount}, Skipped: {skippedCount}.";
                    data.Remark += " (Modify Failed)";
                    return false;
                }

                // ---------------- SUCCESS ----------------
                data.ComponentGuid = connection.Identifier.GUID.ToString();
                data.TeklaStatus = connection.Status;

                insertedCount++;

                connection_status =
                    $"Operation Complete. Inserted: {insertedCount}, Skipped: {skippedCount}.";

                return true;
            }
            catch (Exception ex)
            {
                skippedCount++;
                connection_status = $"Exception: {ex.Message}. Inserted: {insertedCount}, Skipped: {skippedCount}.";
                data.Remark += " (Exception)";
                return false;
            }
        }

    }
}