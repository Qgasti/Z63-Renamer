using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Z63_Renamer
{
    internal class Program
    {
        [STAThread]
        static void Main()
        {
            string currentDir = AppDomain.CurrentDomain.BaseDirectory;
            string workDir = string.Empty;
            var imageExts = new[] { ".jpg", ".nef" };
            var videoExts = new[] { ".mp4", ".nev" };

            var folderBrowser = new FolderBrowserDialog
            {
                Description = "Select folder to process",
                SelectedPath = currentDir,
                ShowNewFolderButton = false
            };
            
            if (folderBrowser.ShowDialog() == DialogResult.OK)
            {
                workDir = folderBrowser.SelectedPath;
            }
            else
            {
                Console.WriteLine("No folder selected. Exiting.");
                return;
            }

            var allFiles = Directory.GetFiles(workDir, "*.*", SearchOption.AllDirectories)
                .Where(f => imageExts.Contains(Path.GetExtension(f).ToLower()) || 
                            videoExts.Contains(Path.GetExtension(f).ToLower()))
                .ToList();

            var images = allFiles.Where(f => imageExts.Contains(Path.GetExtension(f).ToLower())).ToList();
            var videos = allFiles.Where(f => videoExts.Contains(Path.GetExtension(f).ToLower())).ToList();

            ProcessFiles(images, false);
            ProcessFiles(videos, true);

            Console.WriteLine("Rename completed!");
            Console.ReadLine();
        }

        static void ProcessFiles(IEnumerable<string> files, bool isVideo)
        {
            // 將檔案以 "資料夾路徑+副檔名之前的檔名" 進行群組化,確保相同主檔名的檔案能被分在同一組
            var groups = files
                .GroupBy(f => Path.Combine(Path.GetDirectoryName(f) ?? "", Path.GetFileNameWithoutExtension(f)))
                // 變更點1:改為依照群組內第一個檔案的「建立時間 (CreationTime)」排序
                .OrderBy(g => new FileInfo(g.First()).CreationTime) // or LastWriteTime
                .ToList();

            // 建立一個字典來記錄每個日期目前的計數進度
            var dateCounters = new System.Collections.Generic.Dictionary<string, int>();

            foreach (var group in groups)
            {
                // 抓取群組中第一個檔案的建立時間作為 YYYY_MM_DD 同步排序基準
                var firstFile = new FileInfo(group.First());
                // 變更點2:將 LastWriteTime 改為 CreationTime
                string dateStr = firstFile.CreationTime.ToString("yyyy_MM_dd");

                // 如果該日期還沒出現過,就從 1 開始;否則取得目前的計數
                if (!dateCounters.TryGetValue(dateStr, out int count))
                {
                    count = 1;
                }

                foreach (var file in group)
                {
                    var fileInfo = new FileInfo(file);

                    string originalExt = fileInfo.Extension;
                    string ext = originalExt.ToLower();

                    // .NEV 檔案需要將副檔名更改為 .R3D
                    string newExt = ext == ".nev" ? ".R3D" : originalExt;

                    string prefix = isVideo ? "V_" : "";
                    // 以 YYYY_MM_DD_{計數} 格式進行重命名,計數以3位數補零呈現
                    string newName = $"{prefix}{dateStr}_{count:D3}{newExt}";

                    string newDir = fileInfo.DirectoryName ?? "";
                    string newPath = Path.Combine(newDir, newName);

                    try
                    {
                        if (!fileInfo.FullName.Equals(newPath, StringComparison.OrdinalIgnoreCase))
                        {
                            if (!File.Exists(newPath))
                            {
                                File.Move(fileInfo.FullName, newPath);
                                Console.WriteLine($"Renamed: {fileInfo.Name} -> {newName}");
                            }
                            else
                            {
                                Console.WriteLine($"Skip: {newPath} 已存在。");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error renaming {fileInfo.Name}: {ex.Message}");
                    }
                }
                
                // 換到下一個同名檔案群組時,將該日期的計數+1
                dateCounters[dateStr] = count + 1;
            }
        }
    }
}
