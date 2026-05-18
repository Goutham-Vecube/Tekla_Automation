using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Tekla.Structures.Model;

namespace Tekla_Auto_Connection
{
    internal class Jsonloading
    {
        public static string[] GetJsonFilesByConnection(string connectionNumber)
        {
            var model = new Model();
            string modelPath = model.GetInfo().ModelPath;
            string pattern = string.Empty;
            string folderPath = Path.Combine(modelPath, "attributes");

            try
            {
               

                if (!model.GetConnectionStatus())
                    return Array.Empty<string>();

              
                if (!Directory.Exists(folderPath))
                    return Array.Empty<string>();

                // Example match: *.j144
                pattern = $"*.j{connectionNumber}";

          
            }
            catch
            {

            }

            return Directory
              .GetFiles(folderPath, pattern, SearchOption.TopDirectoryOnly)
              .Select(Path.GetFileName)
              .ToArray();

        }

        public static string[] GetAllConnectionNumbers()
        {
            try
            {
                var model = new Model();
                string modelPath = model.GetInfo().ModelPath;
                string folderPath = Path.Combine(modelPath, "attributes");

                if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                    return Array.Empty<string>();

                return Directory
                    .GetFiles(folderPath, "*.j*", SearchOption.TopDirectoryOnly)
                    .Select(file =>
                    {
                        var name = Path.GetFileName(file);

                        int index = name.LastIndexOf(".j", StringComparison.OrdinalIgnoreCase);

                        if (index < 0)
                            return null;

                        return name.Substring(index + 2);
                    })
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToArray();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }
    }
}
