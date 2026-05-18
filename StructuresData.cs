using System.Collections.ObjectModel;
using System.ComponentModel;
using Tekla.Structures;
using Tekla.Structures.Model;
using TSG3D = Tekla.Structures.Geometry3d;

public class CombinedConnectionData
{
    // Primary / Secondary (Parts)
    public string ProfileA { get; set; }
    public string ProfileB { get; set; }
    public string ProfileC { get; set; }
    public string ProfileD { get; set; }

    // Design Objects
    public Design PrimaryBeam { get; set; }
    public Design SecondaryBeam { get; set; }
    public Design SecondaryBeamT { get; set; }
    public Design SecondaryBeamB { get; set; }


    // GUIDs & Identification
    public string PrimaryGuid { get; set; }
    public string SecondaryGuid { get; set; }
    public string SecondaryGuidT { get; set; }
    public string SecondaryGuidB { get; set; }


    // Connection Information

    public int ConnectionNumber { get; set; }
    public string AttributeFile { get; set; }
    public string AttributeSaveAs { get; set; } = "";
    public string Remark { get; set; } = "";
    public string ComponentGuid { get; set; }

    public string Reason { get; set; }

    // Tekla Status
    [Browsable(false)]
    public ConnectionStatusEnum? TeklaStatus { get; set; }

    //Connection side

    public string connectionsideLeft { get; set; }
    public string connectionsideRight { get; set; }
    public string FlWE { get; set; }

    // Member qty and Type
    public string Type { get; set; } = string.Empty;
    public int Quantity { get; set; } = 0;
}

public class Design
{
    #region Basic Properties
    public string Name { get; set; }
    public string Profile { get; set; }
    public string Guid { get; set; }
    public string Grid { get; set; }
    public double Length { get; set; }
    public int SLNO { get; set; }
    #endregion

    #region Coordinates
    public TSG3D.Point Start { get; set; }
    public TSG3D.Point End { get; set; }
    #endregion

    #region Classification
    public string MemberType { get; set; }       // e.g., Yellow / Magenta / Infill
    public string ConnectingSide { get; set; }   // e.g., Near / Far / Main member
    #endregion

    #region Top_elevation
    public string TOE { get; set; }
    public string BOE { get; set; }
    #endregion

    #region Members
    public Beam _beam { get; set; }
    #endregion


}
