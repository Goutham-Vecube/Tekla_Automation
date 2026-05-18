    using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using TD = Tekla.Structures.Drawing;

public static class Tekla_HELPER
{
    public static double Get_double(this string part)
    {
        var Netlength = 0.0;
        if (part == null) return 0.0;
        Netlength = double.Parse(part);
        return Netlength;
    }

    public static string TEKLA_TOPLEVEL(this Part part)
    {
        var Netlength = "";
        if (part == null) return null;
        part.GetReportProperty("TOP_LEVEL_PROJECT", ref Netlength);
        return Netlength;
    }


    public static string TEKLA_BOTTOMLEVEL(this Part part)
    {
        var Netlength = "";
        if (part == null) return null;
        part.GetReportProperty("BOTTOM_LEVEL_PROJECT", ref Netlength);
        return Netlength;
    }
    public static string GetDefaultReportPath(this string DefaultReportName)
    {
        string modelPath = new Model().GetInfo().ModelPath;
        string reportsFolder = Path.Combine(modelPath, "Reports");
        if (!Directory.Exists(reportsFolder))
        {
            Directory.CreateDirectory(reportsFolder);
        }
        return Path.Combine(reportsFolder, DefaultReportName);
    }


    public static double GetPartWeight(this Part part)
    {
        double weight = 0.0;
        part.GetReportProperty("WEIGHT", ref weight);
        return weight;
    }

    public static bool IsColumn(this Part part, string ColumnKeywords)
    {
        if (string.IsNullOrEmpty(part.Name)) return false;
        string upperName = part.Name.ToUpper();
        return ColumnKeywords.Split('|').Any(keyword => upperName.Contains(keyword));
    }
    public static double GetProfileWeight(this Part part)
    {
        double profileWeight = 0.0;
        part.GetReportProperty("WEIGHT_PER_UNIT_LENGTH", ref profileWeight);
        return profileWeight;
    }

    public static Beam GetBeam(this string guid)
    {
        var selector = new Model().GetModelObjectSelector().GetAllObjectsWithType(ModelObject.ModelObjectEnum.BEAM);

        while (selector.MoveNext())
        {
            var beam = selector.Current as Beam;
            if (beam.Identifier.GUID.ToString() == guid)
                return beam;
        }

        return null;
    }

    public static int ParseProfile(this string profile)
    {
        if (string.IsNullOrEmpty(profile)) return 0;
        var digits = new string(profile.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out int val) ? val : 0;
    }

    public static double GetDepth(this Part part)
    {
        // Example: "W16X24"
        string profile = part.GetProfile().ToUpper().Trim();

        // Split into ["W16", "24"]
        var parts = profile.Split('X');

        if (parts.Length != 2)
            throw new FormatException("Profile format must be like W16X24.");

        // Remove the 'W' and parse the depth
        string depthString = parts[0].Replace("W", ""); // "16"

        if (double.TryParse(depthString, out double depth))
            return depth;

        throw new FormatException($"Could not parse depth from profile: {profile}");
    }

    public static double GetK(this Part part)
    {
        double Netlength = 0.0;
        double Radius = 0.0;
        double Webthck = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("PROFILE.ROUNDING_RADIUS_1", ref Radius);
        part.GetReportProperty("PROFILE.FLANGE_THICKNESS", ref Webthck);
        Netlength = Radius + Webthck;
        return Netlength;
    }

    public static double GetRadius(this Part part)
    {
        double Radius = 0.0;
        if (part == null) return Radius;
        part.GetReportProperty("PROFILE.ROUNDING_RADIUS_1", ref Radius);
        return Radius;
    }

    public static string GetName(this Part part)
    {
        var Netlength = "";
        if (part == null) return Netlength;
        part.GetReportProperty("NAME", ref Netlength);
        return Netlength;
    }

    public static string GetProfile(this Part part)
    {
        var Netlength = "";
        if (part == null) return Netlength;
        part.GetReportProperty("PROFILE", ref Netlength);
        return Netlength;
    }

    public static string GetGrid(this Part part)
    {
        var Netlength = "";
        if (part == null) return Netlength;
        part.GetReportProperty("ASSEMBLY.ASSEMBLY_POSITION_CODE", ref Netlength);
        return Netlength;
    }

    public static double Getlength(this Part part)
    {
        double Netlength = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("LENGTH", ref Netlength);
        return Netlength;
    }

    // Input example: "4-5/A-B"
    public static (string value, string text) ExtractTagValues(this string grid)
    {
        if (string.IsNullOrWhiteSpace(grid))
            return (string.Empty, string.Empty);

        var parts = grid.Split('/');
        var value = parts.Length > 0 ? parts[0] : string.Empty;
        var text = parts.Length > 1 ? parts[1] : string.Empty;

        return (value.Trim(), text.Trim());
    }

    // Input example: "4-5" → ("4","5")   or "5" → ("5","")
    public static (string value, string text) Extract_Grid(this string gridPart)
    {
        if (string.IsNullOrWhiteSpace(gridPart))
            return (string.Empty, string.Empty);

        var parts = gridPart.Split('-');

        if (parts.Length == 1)
            return (parts[0].Trim(), string.Empty);

        if (parts.Length >= 2)
            return (parts[0].Trim(), parts[1].Trim());

        return (string.Empty, string.Empty);
    }

    public static string Getreports(this Model model, string reportname)
    {
        var modelPath = model.GetInfo().ModelPath;
        var path = Path.Combine(modelPath, "APPDATA").GetDirectory(reportname);
        return Path.Combine(path, reportname);
    }

    public static string GetDirectory(this string Folder, string reportname)
    {
        if (Directory.Exists(Folder)) return Folder;
        Directory.CreateDirectory(Folder);
        return Path.Combine(Folder, reportname);
    }

    public static bool IsSectionMark(this TD.DrawingObject obj)
    {
        return obj is TD.SectionMark ||
               obj is TD.SectionMarkBase ||
               obj is TD.CurvedSectionMark;
    }

    public static bool Viewinside(this TD.ViewBase view, TD.RectangleBoundingBox boundingBox)
    {
        var _Boundingbox = view.GetAxisAlignedBoundingBox();

        const double margin = 50.8;

        var viewLowerLeftX = _Boundingbox.LowerLeft.X;

        var viewLowerLeftY = _Boundingbox.LowerLeft.Y;

        var viewLowerRightX = _Boundingbox.LowerRight.X;

        var viewLowerRightY = _Boundingbox.LowerRight.Y;


        var _BoundingboxLowerLeftX = boundingBox.LowerLeft.X - margin;

        var _BoundingboxLowerLeftY = boundingBox.LowerLeft.Y - margin;

        var _BoundingboxLowerRightX = boundingBox.LowerRight.X - margin;

        var _BoundingboxLowerRightY = boundingBox.LowerRight.Y - margin;





        var viewUpperRightX = _Boundingbox.UpperRight.X;

        var viewUpperRightY = _Boundingbox.UpperRight.Y;

        var viewUpperLeftX = _Boundingbox.UpperLeft.X;

        var viewUpperLeftY = _Boundingbox.UpperLeft.Y;


        var _BoundingboxUpperLeftX = boundingBox.UpperLeft.X + margin;


        var _BoundingboxUpperLeftY = boundingBox.UpperLeft.Y + margin;


        var _BoundingboxUpperRightX = boundingBox.UpperRight.X + margin;


        var _BoundingboxUpperRightY = boundingBox.UpperRight.Y + margin;

        var isInside =
          viewLowerLeftX >= _BoundingboxLowerLeftX &&
          viewLowerLeftY >= _BoundingboxLowerLeftY &&
          viewUpperRightX <= _BoundingboxUpperRightX &&
          viewUpperRightY <= _BoundingboxUpperRightY;


        return isInside;
    }

    public static bool TEKSetworkpla(this Part part)
    {
        Model model = new Model();
        TransformationPlane savedPlane = model.GetWorkPlaneHandler().GetCurrentTransformationPlane();
        model.GetWorkPlaneHandler().SetCurrentTransformationPlane(new TransformationPlane(part.GetCoordinateSystem()));

        part.Select();
        return true;
    }

    public static bool TEKRedraw(this Part part)
    {
        Model model = new Model();
        TransformationPlane savedPlane = model.GetWorkPlaneHandler().GetCurrentTransformationPlane();
        model.GetWorkPlaneHandler().SetCurrentTransformationPlane(new TransformationPlane(part.GetCoordinateSystem()));

        part.Select();

        model.GetWorkPlaneHandler().SetCurrentTransformationPlane(savedPlane);
        return true;
    }

    public static bool TEK_RESET(this Model model)
    {
        TransformationPlane savedPlane = model.GetWorkPlaneHandler().GetCurrentTransformationPlane();
        model.GetWorkPlaneHandler().SetCurrentTransformationPlane(new TransformationPlane());
        model.GetWorkPlaneHandler().SetCurrentTransformationPlane(savedPlane);
        return true;
    }

    public static string RunDrawingMacro(this string macroName)
    {
        Tekla.Structures.Model.Operations.Operation.RunMacro(macroName);
        return "";
    }

    public static double GetNetlength(this Part part)
    {
        double Netlength = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("LENGTH_NET", ref Netlength);
        return Netlength;
    }

    public static double GetWidth(this Part part)
    {
        double Netlength = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("WIDTH", ref Netlength);
        return Netlength;
    }

    public static double GetHeight(this Part part)
    {
        double Netlength = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("HEIGHT", ref Netlength);
        return Netlength;
    }

    public static double CGX(this Part part)
    {
        double Netlength = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("COG_X", ref Netlength);
        return Netlength;
    }
    public static double CGY(this Part part)
    {
        double Netlength = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("COG_Y", ref Netlength);
        return Netlength;
    }
    public static double CGZ(this Part part)
    {
        double Netlength = 0.0;
        if (part == null) return Netlength;
        part.GetReportProperty("COG_Z", ref Netlength);
        return Netlength;
    }
    public static int ISMAINPART(this Part part)
    {
        var Netlength = 0;
        if (part == null) return Netlength;
        part.GetReportProperty("MAIN_PART", ref Netlength);
        return Netlength;
    }

    public static double GetThK(this Part part)
    {
        double Netlength = 0.0;
        part.GetReportProperty("PROFILE.FLANGE_THICKNESS", ref Netlength);
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.FLANGE_THICKNESS_B", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.FLANGE_THICKNESS_1", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.FLANGE_THICKNESS_2", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.FLANGE_THICKNESS_U", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.PLATE_THICKNESS", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.WEB_THICKNESS", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.WEB_THICKNESS1", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.WEB_THICKNESS2", ref Netlength);
        }
        return Netlength;
    }

    public static double Get_GAGE(this Part part)
    {
        double Netlength = 0.0;
        part.GetReportProperty("PROFILE.GAGE_DISTANCE_I", ref Netlength);
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.GAGE_DISTANCE_C", ref Netlength);
        }
        if (Netlength == 0.0)
        {
            part.GetReportProperty("PROFILE.GAGE_DISTANCE_T", ref Netlength);
        }
        return Netlength;
    }

    public static string Get_Left_Connection(this Part part)
    {
  
        var Netlength = "";
        part.GetReportProperty("CONN_CODE_END1", ref Netlength);
        return Netlength;
    }


    public static string Get_Right_Connection(this Part part)
    {
        var Netlength = "";
        part.GetReportProperty("CONN_CODE_END2", ref Netlength);
        return Netlength;
    }

    public static string GetInches(this double mm, bool check = false)
    {
        Tekla.Structures.Datatype.Distance distance = new Tekla.Structures.Datatype.Distance(mm);
        var inchecs = distance.ToFractionalFeetAndInchesString();
        return inchecs;
    }

    public static double ToInches(this string feetInchesString)
    {
        Tekla.Structures.Datatype.Distance myDistance = Tekla.Structures.Datatype.Distance.FromFractionalFeetAndInchesString(feetInchesString, CultureInfo.InvariantCulture, Tekla.Structures.Datatype.Distance.UnitType.Inch);
        double distanceInMillimeters = myDistance.Millimeters;

        return distanceInMillimeters;

    }

    public static string GetGUID(this Part part)
    {
        if (part == null)
        {
            return "";
        }
        return part.Identifier.GUID.ToString();
    }

    public static string GetASSEMBLY_POS(this Part part)
    {
        string Netlength = "";
        part.GetReportProperty("ASSEMBLY_POS", ref Netlength);
        return Netlength;
    }

    public static double Roundoff(this double value, bool check = false)
    {
        var Round = 0.0;

        if (check == true)
        {
            Round = Math.Round(value, 2);
        }
        else
        {
            Round = Math.Round(value, 1);
        }
        return Round;
    }

    public static string TEK_TOPLEVEL(this Part part)
    {
        var Netlength = "";
        if (part == null) return null;
        part.GetReportProperty("TOP_LEVEL_PROJECT", ref Netlength);
        return Netlength;
    }


    public static string TEK_BOTTOMLEVEL(this Part part)
    {
        var Netlength = "";
        if (part == null) return null;
        part.GetReportProperty("BOTTOM_LEVEL_PROJECT", ref Netlength);
        return Netlength;
    }

    public static readonly ArrayList _AllReportStringProperties = new ArrayList { "ADDRESS", "ALIAS_NAME1", "ALIAS_NAME2", "ALIAS_NAME3", "ANALYSIS_MODEL_NAME",
                "ASSEMBLY_BOTTOM_LEVEL", "ASSEMBLY_BOTTOM_LEVEL_BASEPOINT", "ASSEMBLY_BOTTOM_LEVEL_GLOBAL",
                "ASSEMBLY_BOTTOM_LEVEL_PROJECT", "ASSEMBLY_DEFAULT_PREFIX", "ASSEMBLY_NAME", "ASSEMBLY_POS",
                "ASSEMBLY_POSITION_CODE", "ASSEMBLY_PREFIX", "ASSEMBLY_TOP_LEVEL", "ASSEMBLY_TOP_LEVEL_BASEPOINT",
                "ASSEMBLY_TOP_LEVEL_GLOBAL", "ASSEMBLY_TOP_LEVEL_PROJECT", "BOLT_STANDARD", "BOTTOM_LEVEL",
                "BOTTOM_LEVEL_BASEPOINT", "BOTTOM_LEVEL_GLOBAL", "BOTTOM_LEVEL_PROJECT", "BUILDER", "CAST_UNIT_NAME",
                "CAST_UNIT_POS", "CAST_UNIT_POSITION_CODE", "CAST_UNIT_PREFIX", "CAST_UNIT_TYPE",
                "CAST_UNIT_VERTICAL_POSITION_CODE", "CATALOG_NAME", "CC_DIAMETER_CROSS", "CC_DIAMETER_LONG",
                "CC_EXACT", "CC_EXACT_CROSS", "CC_EXACT_LONG", "CC_TARGET", "CHANGES", "CHECKED_BY", "CLASS",
                "CLASS_ATTR", "CODE", "COLOR", "COMMENT", "CONCRETE_MIXTURE", "CONNECTED_ASSEMBLIES",
                "CONNECTED_PARTS", "CONNECTION_CODE", "CONNECTION_DSTV", "CONTENTTYPE", "CONTRACTOR", "COUNTRY",
                "CURRENT_USER", "DELIVERY", "DESCRIPTION", "DESIGNER", "DIM_R_ALL", "DIRECTION", "DISCIPLINE",
                "DR_PART_POS", "EXTERNAL_GUID", "FILTER", "FIXING_METHOD", "FLANGE_THICKNESS_B", "FLANGE_THICKNESS_U",
                "FLANGE_WIDTH_B", "FLANGE_WIDTH_U", "FINISH", "GRADE", "GROUP_NAME", "GROUP_POS", "GROUP_TYPENAME",
                "GUID", "HEAD_TYPE", "HOOK_END_ANGLE", "HOOK_START_ANGLE", "INFO1", "INFO2", "LAST", "LAST_CREATED_BY",
                "LAST_CHECKED_BY", "LAST_DESCRIPTION", "LAST_DELIVERY", "LAST_INFO1", "LAST_INFO2", "LAST_MARK",
                "LAST_APPROVED_BY", "LAST_TEXT1", "LAST_TEXT2", "LAST_TEXT3", "LAYER", "LOCATION", "LOCKED_BY",
                "READY_FOR_ISSUE_BY", "LOT_NAME", "MAGNITUDEINFO", "MARK", "MATERIAL", "MATERIAL_TYPE", "MESH_POS",
                "MODEL", "MODEL_PATH", "MODIFIED", "MODIFIED_ACTION", "MODIFIED_BY", "NAME", "NAME_BASE", "NAME_FULL",
                "NAME_SHORT", "OBJECT", "OBJECT_DESCRIPTION", "OBJECT_LOCKED", "OBJECT_TYPE", "OWNER", "PART_POS",
                "PART_PREFIX", "PLATE_TOP_VIEW", "PLOTFILE", "POUR_NUMBER", "POUR_PHASE", "POUR_TYPE", "PREFIX",
                "PRELIM_MARK", "PRELIM_ASSEM_MARK", "PRODUCT_NAME", "PROFILE", "PROFILE_TYPE", "PROFILE_WEIGHT_NET",
                "APPROVED_BY", "PULLOUT", "REBAR_ASSEMBLY_TYPE", "REBAR_POS", "REGION", "REVISION_CODE", "SAWING_ITEM",
                "SCALE", "SCALE1", "SCALE2", "SCALE3", "SCALE4", "SCALE5", "SHAPE", "SHAPE_INTERNAL", "SITE_WORKSHOP",
                "SIZE", "STRAND_POS", "STRAND_UNBONDED", "STRAND_DEBONDED_STRANDS_1", "STRAND_DEBONDED_STRANDS_2",
                "STRAND_DEBONDED_STRANDS_3", "STRAND_DEBONDED_STRANDS_4", "STRAND_DEBONDED_STRANDS_5", "SURFACING_NAME",
                "TASKTYPE", "TEXT1", "TEXT2", "TEXT3", "TIME", "TITLE", "TITLE1", "TITLE2", "TITLE3", "TOP_LEVEL",
                "TOP_LEVEL_BASEPOINT", "TOP_LEVEL_GLOBAL", "TOP_LEVEL_PROJECT", "TOUCHED", "TOUCHED_ACTION", "TOUCHED_BY",
                "TOWN", "TYPE", "TYPE1", "TYPE2", "TYPE3", "TYPE4", "TYPENAME", "USAGE", "USER", "USER_PHASE", "VENDOR",
                "WELD_ASSEMBLYTYPE", "WELD_DIM_TYPE", "WELD_DIRECTION_X", "WELD_DIRECTION_Y", "WELD_DIRECTION_Z",
                "WELD_EDGE_AROUND", "WELD_ERRORLIST", "WELD_FATHER_CODE", "WELD_FATHER_NUMBER", "WELD_FILLTYPE1",
                "WELD_FILLTYPE2", "WELD_FINISH1", "WELD_FINISH2", "WELD_LOGICAL_WELD", "WELD_NDT_INSPECTION", "WELD_NUMBER",
                "WELD_NUMBER_PREFIX", "WELD_POSITION", "WELD_PROCESS_TYPE", "WELD_SIZE_PREFIX_ABOVE", "WELD_SIZE_PREFIX_BELOW",
                "WELD_TEXT", "WELD_TYPE1", "WELD_TYPE2" };

    public static readonly ArrayList _AllReportDoubleProperties = new ArrayList { "ANG_S", "ANG_T", "ANG_U", "ANG_U_MAX", "ANG_U_MIN", "ANG_V", "ANG_V_MAX", "ANG_V_MIN", "ANGLE", "AREA",
                "AREA_GROSS", "AREA_NET", "AREA_PER_TONS", "AREA_PLAN", "AREA_PROJECTION_GXY_NET", "AREA_PROJECTION_GXZ_NET",
                "AREA_PROJECTION_GYZ_NET", "AREA_PROJECTION_GXY_GROSS", "AREA_PROJECTION_GXZ_GROSS", "AREA_PROJECTION_GYZ_GROSS",
                "AREA_PROJECTION_XY_NET", "AREA_PROJECTION_XZ_NET", "AREA_PROJECTION_YZ_NET", "AREA_PROJECTION_XY_GROSS",
                "AREA_PROJECTION_XZ_GROSS", "AREA_PROJECTION_YZ_GROSS", "AREA_PGZ", "AREA_NGZ", "AREA_PGX", "AREA_NGX",
                "AREA_PGY", "AREA_NGY", "AREA_PZ", "AREA_NZ", "AREA_PX", "AREA_NX", "AREA_PY", "AREA_NY", "AREA_FORM_TOP",
                "AREA_FORM_BOTTOM", "AREA_FORM_SIDE", "AREA_FORM_TOP_GLOBAL", "AREA_FORM_BOTTOM_GLOBAL", "AREA_FORM_SIDE_GLOBAL",
                "ASSEMBLY_BOTTOM_LEVEL_UNFORMATTED", "ASSEMBLY_BOTTOM_LEVEL_UNFORMATTED_BASEPOINT",
                "ASSEMBLY_BOTTOM_LEVEL_UNFORMATTED_PROJECT", "ASSEMBLY_BOTTOM_LEVEL_GLOBAL_UNFORMATTED",
                "ASSEMBLY_PLWEIGHT", "ASSEMBLY_TOP_LEVEL_UNFORMATTED", "ASSEMBLY_TOP_LEVEL_UNFORMATTED_BASEPOINT",
                "ASSEMBLY_TOP_LEVEL_UNFORMATTED_PROJECT", "ASSEMBLY_TOP_LEVEL_GLOBAL_UNFORMATTED", "ASSEMBLY_WEIGHT",
                "BOLT_EDGE_DISTANCE", "BOLT_EDGE_DISTANCE_MIN", "BOLT_MATERIAL_LENGTH", "BOLT_THREAD_LENGTH", "BOUNDING_BOX_MIN_X",
                "BOUNDING_BOX_MIN_Y", "BOUNDING_BOX_MIN_Z", "BOUNDING_BOX_MIN_X_BASEPOINT", "BOUNDING_BOX_MIN_Y_BASEPOINT",
                "BOUNDING_BOX_MIN_Z_BASEPOINT", "BOUNDING_BOX_MIN_X_PROJECT", "BOUNDING_BOX_MIN_Y_PROJECT",
                "BOUNDING_BOX_MIN_Z_PROJECT", "BOUNDING_BOX_MAX_X", "BOUNDING_BOX_MAX_Y", "BOUNDING_BOX_MAX_Z",
                "BOUNDING_BOX_MAX_X_BASEPOINT", "BOUNDING_BOX_MAX_Y_BASEPOINT", "BOUNDING_BOX_MAX_Z_BASEPOINT",
                "BOUNDING_BOX_MAX_X_PROJECT", "BOUNDING_BOX_MAX_Y_PROJECT", "BOUNDING_BOX_MAX_Z_PROJECT", "BOUNDING_BOX_X",
                "BOUNDING_BOX_Y", "BOUNDING_BOX_Z", "CANTILEVER", "CAST_UNIT_HEIGHT_ONLY_CONCRETE_PARTS",
                "CAST_UNIT_HEIGHT_ONLY_PARTS", "CAST_UNIT_HEIGHT_TOTAL", "CAST_UNIT_LENGTH_ONLY_CONCRETE_PARTS",
                "CAST_UNIT_LENGTH_ONLY_PARTS", "CAST_UNIT_LENGTH_TOTAL", "CAST_UNIT_REBAR_WEIGHT", "CAST_UNIT_WIDTH_ONLY_CONCRETE_PARTS",
                "CAST_UNIT_WIDTH_ONLY_PARTS", "CAST_UNIT_WIDTH_TOTAL", "CC_DIAMETER_MAX_CROSS", "CC_DIAMETER_MAX_LONG",
                "CC_DIAMETER_MIN_CROSS", "CC_DIAMETER_MIN_LONG", "COG_X", "COG_Y", "COG_Z", "COG_X_BASEPOINT", "COG_Y_BASEPOINT",
                "COG_Z_BASEPOINT", "COG_X_PROJECT", "COG_Y_PROJECT", "COG_Z_PROJECT", "COMPLETENESS", "CONCRETE_COVER_END",
                "CONCRETE_COVER_FROM_PLANE", "CONCRETE_COVER_ON_PLANE", "CONCRETE_COVER_ON_PLANE_MAX", "CONCRETE_COVER_ON_PLANE_MIN",
                "CONCRETE_COVER_START", "COVER_AREA", "CROSS_SECTION_AREA", "CROSS_SECTION_AREA_START", "CROSS_SECTION_AREA_END",
                "DEPTH", "DIAMETER", "DIAMETER_1", "DIAMETER_2", "DIAMETER_ACTUAL", "DIAMETER_NOMINAL", "DIAMETER_X", "DIAMETER_Y",
                "DIM_A", "DIM_A_MAX", "DIM_A_MIN", "DIM_B", "DIM_B_MAX", "DIM_B_MIN", "DIM_C", "DIM_C_MAX", "DIM_C_MIN", "DIM_D",
                "DIM_D_MAX", "DIM_D_MIN", "DIM_E", "DIM_E_MAX", "DIM_E_MIN", "DIM_F", "DIM_F_MAX", "DIM_F_MIN", "DIM_G", "DIM_G_MAX",
                "DIM_G_MIN", "DIM_H1", "DIM_H1_MAX", "DIM_H1_MIN", "DIM_H2", "DIM_H2_MAX", "DIM_H2_MIN", "DIM_I", "DIM_I_MAX",
                "DIM_I_MIN", "DIM_J", "DIM_J_MAX", "DIM_J_MIN", "DIM_K1", "DIM_K1_MAX", "DIM_K1_MIN", "DIM_K2", "DIM_K2_MAX",
                "DIM_K2_MIN", "DIM_K", "DIM_K_MAX", "DIM_K_MIN", "DIM_L", "DIM_L_MAX", "DIM_L_MIN", "DIM_O", "DIM_O_MAX", "DIM_O_MIN",
                "DIM_R", "DIM_R_MAX", "DIM_R_MIN", "DIM_TD", "DIM_TD_MAX", "DIM_TD_MIN", "DIM_WEIGHT", "DIM_X", "DIM_X_MAX",
                "DIM_X_MIN", "DIM_Y", "DIM_Y_MAX", "DIM_Y_MIN", "DIMENSION_A", "DIMENSION_B", "DISPERSIONANGLE",
                "DR_DEFAULT_HOLE_SIZE", "DR_DEFAULT_WELD_SIZE", "ECCENTRICITY_X", "ECCENTRICITY_Y", "EDGE_FOLD", "EDGE_FOLD_1",
                "EDGE_FOLD_2", "END_X", "END_Y", "END_Z", "END_X_BASEPOINT", "END_Y_BASEPOINT", "END_Z_BASEPOINT", "END_X_PROJECT",
                "END_Y_PROJECT", "END_Z_PROJECT", "END_X_IN_WORK_PLANE", "END_Y_IN_WORK_PLANE", "END_Z_IN_WORK_PLANE",
                "END1_ANGLE_Y", "END1_ANGLE_Z", "END1_CUT_ANGLE_Y", "END1_CUT_ANGLE_Z", "END2_ANGLE_Y", "END2_ANGLE_Z",
                "END2_CUT_ANGLE_Y", "END2_CUT_ANGLE_Z", "EXTRA_LENGTH", "FLANGE_LENGTH_B", "FLANGE_LENGTH_U", "FLANGE_SLOPE_RATIO",
                "FLANGE_THICKNESS", "FLANGE_THICKNESS_1", "FLANGE_THICKNESS_2", "FLANGE_WIDTH", "FLANGE_WIDTH_1", "FLANGE_WIDTH_2",
                "HEIGHT", "HEIGHT_1", "HEIGHT_2", "HEIGHT_3", "HEIGHT_4", "HOLE_TOLERANCE", "HOOK_END", "HOOK_END_RADIUS",
                "HOOK_END_LENGTH", "HOOK_START", "HOOK_START_RADIUS", "HOOK_START_LENGTH", "INNER_DIAMETER", "LEG_LENGTH_END",
                "LEG_LENGTH_START", "LENGTH", "LENGTH_GROSS", "LENGTH_MAX", "LENGTH_MIN", "LONGHOLE_MAX", "LONGHOLE_MIN",
                "LENGTH_NET", "MAJOR_AXIS_LENGTH_1", "MAJOR_AXIS_LENGTH_2", "MINOR_AXIS_LENGTH_1", "MINOR_AXIS_LENGTH_2",
                "MODULUS_OF_ELASTICITY", "MOMENT_OF_INERTIA_X", "MOMENT_OF_INERTIA_Y", "MORTAR_VOLUME", "NEUTRAL_AXIS_LOCATION_ELASTIC_X",
                "NEUTRAL_AXIS_LOCATION_ELASTIC_Y", "NEUTRAL_AXIS_LOCATION_PLASTIC_X", "NEUTRAL_AXIS_LOCATION_PLASTIC_Y",
                "NORMALIZED_WARPING_CONSTANT", "ORIGIN_X", "ORIGIN_Y", "ORIGIN_Z", "ORIGIN_X_BASEPOINT", "ORIGIN_Y_BASEPOINT",
                "ORIGIN_Z_BASEPOINT", "ORIGIN_X_PROJECT", "ORIGIN_Y_PROJECT", "ORIGIN_Z_PROJECT", "PERCENT_COMPLETE", "PERIMETER",
                "PLASTIC_MODULUS_X", "PLASTIC_MODULUS_Y", "PLATE_DENSITY", "PLATE_THICKNESS", "POISSONS_RATIO",
                "POLAR_RADIUS_OF_GYRATION", "POSITION_X", "POSITION_Y", "POSITION_Z", "PRIMARYWEIGHT", "PROFILE_DENSITY",
                "PROFILE_WEIGHT", "PROFILE_WEIGHT_NET", "RADIUS", "RADIUS_OF_GYRATION_X", "RADIUS_OF_GYRATION_Y", "RAIL_ANGLE",
                "RAIL_OFFSET", "RAIL_RADIUS", "REBAR_MESH_LEFT_OVERHANG_LONG", "REBAR_MESH_RIGHT_OVERHANG_LONG",
                "REBAR_MESH_LEFT_OVERHANG_CROSS", "REBAR_MESH_RIGHT_OVERHANG_CROSS", "RESULTANT_X", "RESULTANT_Y", "RESULTANT_Z",
                "RESULTANT_LOCAL_X", "RESULTANT_LOCAL_Y", "RESULTANT_LOCAL_Z", "ROUNDING_RADIUS", "ROUNDING_RADIUS_1", "ROUNDING_RADIUS_2", "ROW_IN_ALLPAGES", "ROW_IN_PAGE",
                "SAWING_ITEM", "SCALE", "SCALE1", "SCALE2", "SCALE3", "SCALE4", "SCALE5", "SECTION_MODULUS_X",
                "SECTION_MODULUS_Y", "SERIAL_NUMBER", "START_NUMBER", "SHAPE", "SHAPE_INTERNAL", "SHEAR_CENTER_LOCATION",
                "SIMILAR_TO_MAIN_PART", "SITE_WORKSHOP", "SIZE", "SORT_OF_E_x_Cw_PER_G_x_J", "SPANNING", "SPANNINGDIRECTION_X",
                "SPANNINGDIRECTION_Y", "SPANNINGDIRECTION_Z", "SPIRAL_ROTATION_ANGLE", "SPIRAL_ROTATION_AXIS_BASE_POINT_X",
                "SPIRAL_ROTATION_AXIS_BASE_POINT_Y", "SPIRAL_ROTATION_AXIS_BASE_POINT_Z", "SPIRAL_ROTATION_AXIS_BASE_POINT_X_PROJECT",
                "SPIRAL_ROTATION_AXIS_BASE_POINT_Y_PROJECT", "SPIRAL_ROTATION_AXIS_BASE_POINT_Z_PROJECT",
                "SPIRAL_ROTATION_AXIS_BASE_POINT_X_BASEPOINT", "SPIRAL_ROTATION_AXIS_BASE_POINT_Y_BASEPOINT",
                "SPIRAL_ROTATION_AXIS_BASE_POINT_Z_BASEPOINT", "SPIRAL_ROTATION_AXIS_BASE_POINT_X_IN_WORK_PLANE",
                "SPIRAL_ROTATION_AXIS_BASE_POINT_Y_IN_WORK_PLANE", "SPIRAL_ROTATION_AXIS_BASE_POINT_Z_IN_WORK_PLANE",
                "SPIRAL_ROTATION_AXIS_UP_POINT_X", "SPIRAL_ROTATION_AXIS_UP_POINT_Y", "SPIRAL_ROTATION_AXIS_UP_POINT_Z",
                "SPIRAL_ROTATION_AXIS_UP_POINT_X_PROJECT", "SPIRAL_ROTATION_AXIS_UP_POINT_Y_PROJECT",
                "SPIRAL_ROTATION_AXIS_UP_POINT_Z_PROJECT", "SPIRAL_ROTATION_AXIS_UP_POINT_X_BASEPOINT",
                "SPIRAL_ROTATION_AXIS_UP_POINT_Y_BASEPOINT", "SPIRAL_ROTATION_AXIS_UP_POINT_Z_BASEPOINT",
                "SPIRAL_ROTATION_AXIS_UP_POINT_X_IN_WORK_PLANE", "SPIRAL_ROTATION_AXIS_UP_POINT_Y_IN_WORK_PLANE",
                "SPIRAL_ROTATION_AXIS_UP_POINT_Z_IN_WORK_PLANE", "SPIRAL_TOTAL_RISE", "SPIRAL_TWIST_START", "SPIRAL_TWIST_END",
                "START_X", "START_Y", "START_Z", "START_X_BASEPOINT", "START_Y_BASEPOINT", "START_Z_BASEPOINT",
                "START_X_IN_WORK_PLANE", "START_Y_IN_WORK_PLANE", "START_Z_IN_WORK_PLANE", "START_X_PROJECT", "START_Y_PROJECT",
                "START_Z_PROJECT", "STATICAL_MOMENT_Qf", "STATICAL_MOMENT_Qw", "STIFFENER_DIMENSION", "STIFFENER_DIMENSION_1",
                "STIFFENER_DIMENSION_2", "STIFFENER_DIMENSION_3", "STRAND_PULL_FORCE", "SUBTYPE", "SUPPLEMENT_PART_WEIGHT",
                "TANGENT_OF_PRINCIPAL_AXIS_ANGLE", "THERMAL_DILATATION", "THICKNESS", "THREAD_LENGTH_START", "THREAD_LENGTH_END",
                "EXTRA_LENGTH_START", "EXTRA_LENGTH_END", "TILE_VOLUME", "TORSIONAL_CONSTANT", "VOLUME", "VOLUME_GROSS",
                "VOLUME_NET", "VOLUME_ONLY_CONCRETE_PARTS", "VOLUME_ONLY_POUR_OBJECT", "VOLUME_NET_ONLY_CONCRETE_PARTS",
                "WARPING_CONSTANT", "WARPING_STATICAL_MOMENT", "WASHER_THICKNESS", "WEB_HEIGHT", "WEB_LENGTH", "WEB_THICKNESS",
                "WEB_THICKNESS_1", "WEB_THICKNESS_2", "WEB_WIDTH", "WEIGHT", "WEIGHT_GROSS", "WEIGHT_M", "WEIGHT_MAX",
                "WEIGHT_MIN", "WEIGHT_NET", "WEIGHT_ONLY_CONCRETE_PARTS", "WEIGHT_NET_ONLY_CONCRETE_PARTS",
                "WEIGHT_PER_UNIT_LENGTH", "WEIGHT_TOTAL", "WELD_ACTUAL_LENGTH1", "WELD_ACTUAL_LENGTH2", "WELD_ANGLE1",
                "WELD_ANGLE2", "WELD_CROSSSECTION_AREA1", "WELD_CROSSSECTION_AREA2", "WELD_DEFAULT", "WELD_PERIOD1",
                "WELD_PERIOD2", "WELD_POSITION_X", "WELD_POSITION_Y", "WELD_POSITION_Z", "WELD_ROOT_FACE_THICKNESS",
                "WELD_ROOT_FACE_THICKNESS2", "WELD_ROOT_OPENING", "WELD_ROOT_OPENING2", "WELD_SIZE1", "WELD_SIZE2", "WELD_VOLUME",
                "WIDTH", "WIDTH_1", "WIDTH_2", "X_DIRECTION_WIDTH", "Y_DIRECTION_WIDTH"
            };

    public static readonly ArrayList _AllReportIntegerProperties = new ArrayList { "ACN", "ACTIVE_DESIGN_CODE", "ACTUAL_STARTDATE", "ACTUAL_ENDDATE", "ADDED_TO_REBAR_ASSEMBLY",
                "ADDED_TO_POUR_UNIT", "ASSEMBLY_SERIAL_NUMBER", "ASSEMBLY_START_NUMBER", "ASSOCIATED_OBJECT_ID",
                "ATTACHED_TO", "ATTACHEDPARTID", "AUTOPRIMARYWEIGHT", "BOLT_COUNTERSUNK", "BOLT_NPARTS",
                "CAST_UNIT_SERIAL_NUMBER", "CC", "CC_CROSS", "CC_LONG", "CC_MAX", "CC_MAX_CROSS", "CC_MAX_LONG",
                "CC_MIN", "CC_MIN_CROSS", "CC_MIN_LONG", "COMPATIBLE", "CONNECTION_ERROR", "CONNECTION_GROUP",
                "CONNECTION_NUMBER", "CONNECTION_RUNNING_NUMBER", "CONTINUOUSBEAMMODE", "CURRENT_PHASE",
                "CURVED_SEGMENTS", "DATE", "DATE_CHECKED", "DATE_CREATE", "DATE_END", "DATE_ISSUE", "DATE_LAST",
                "DATE_MODIFY", "DATE_PLOT", "DATE_APPROVED", "DATE_START", "END1_CODE", "END1_SKEW", "END2_CODE",
                "END2_SKEW", "FILTERINCLUDE", "GROUP_ID", "GROUP_TYPE", "HAS_CONNECTIONS", "HAS_HOLES", "HIERARCHY_LEVEL",
                "ID", "INCOMPATIBLE", "IS_BENT_PLATE", "IS_CONCEPTUAL", "IS_CURVED", "IS_FROZEN", "IS_ISSUED", "IS_ITEM",
                "IS_LOCKED", "IS_READY_FOR_ISSUE", "IS_POLYBEAM", "IS_POUR_BREAK_VALID", "IS_REBARSET_BAR", "IS_SPIRAL_BEAM",
                "IS_LOFTED_PART", "LAST_DATE_CREATE", "LAST_DATE_CHECKED", "LAST_DATE_APPROVED", "LOT_NUMBER", "MAIN_PART",
                "MODEL_TOTAL", "NUMBER#1", "NUMBER_IN_PHASE(X)", "NUMBER_IN_DRAWING", "NUMBER_OF_BARS_IN_GROUP",
                "NUMBER_OF_TILE_TYPES", "PAGE", "PART_SERIAL_NUMBER", "PART_START_NUMBER", "PCS", "PHASE", "PLANNED_STARTDATE",
                "PLANNED_ENDDATE", "ROW_IN_ALLPAGES", "ROW_IN_PAGE", "SERIAL_NUMBER", "START_NUMBER", "STRAND_N_PATTERN",
                "STRAND_N_STRAND", "THREAD_IN_MATERIAL", "THREAD_LENGTH_START", "THREAD_LENGTH_END", "EXTRA_LENGTH_START",
                "EXTRA_LENGTH_END", "TILE_VOLUME", "TYPENUMBER", "USAGE_VALUE"
            };
}

public static class ObservableCollectionExtensions
{
    public static void AddRange<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
