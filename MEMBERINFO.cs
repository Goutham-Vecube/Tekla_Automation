using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tekla.Structures.Model;
using Tekla.Structures.Geometry3d;
using System.Collections.ObjectModel;

namespace Tekla_Auto_Connection
{
    internal class MEMBERINFO
    {
        public  static ObservableCollection<Design> ExtractSelectedBeams(bool scanSelection)
        {
            Tekla.Structures.Model.Operations.Operation.ProgressBar progressBar = new Tekla.Structures.Model.Operations.Operation.ProgressBar();
            int i = 0;

            progressBar.Display(100, "Please wait...", "Member_Processing...", "Cancel", "Processing........");

            var beamList = new ObservableCollection<Design>();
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


            if (objectEnumerator.GetSize() < 0)
            {
                return beamList;
            }
            while (objectEnumerator.MoveNext())
            {
                int Viewmarkcount = objectEnumerator.GetSize();//5475
                i++;
                if (i % 10 == 0)
                {
                    if (progressBar.Canceled())
                    {
                        progressBar.Close();
                        break;
                    }

                    progressBar.SetProgress(i.ToString(), 100 * i / Viewmarkcount);
                }
                if (objectEnumerator.Current is Beam beam)
                    beamList.Add(ConvertToDesign(beam));
            }
            progressBar.Close();
            return beamList;
        }

        private static Design ConvertToDesign(Beam beam)
        {
            return new Design
            {
                _beam = beam,
                Guid = beam.Identifier.GUID.ToString(),
                Name = beam.GetName(),
                Profile = beam.GetProfile(),
                Grid = beam.GetGrid(),
                Length = beam.Getlength(),

                Start = new Point(
                    beam.StartPoint.X,
                    beam.StartPoint.Y,
                    beam.StartPoint.Z),

                End = new Point(
                    beam.EndPoint.X,
                    beam.EndPoint.Y,
                    beam.EndPoint.Z),

                // Role classification will be filled later by BeamComparer
                MemberType = string.Empty,
                ConnectingSide = string.Empty,

                TOE = beam.TEKLA_TOPLEVEL(),
                BOE = beam.TEKLA_BOTTOMLEVEL()
            };
        }
    }
}

