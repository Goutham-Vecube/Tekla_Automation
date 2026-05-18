using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Tekla.Structures;
using Tekla.Structures.Model;
using TSMUI = Tekla.Structures.Model.UI;

namespace Tekla_Auto_Connection
{
    public partial class MainWindow : Window
    {
        #region Global data
        private Model _model;
        private bool _isUpdatingFromModel = false;
        public ObservableCollection<CombinedConnectionData> IntersectionResults { get; set; }
        public ObservableCollection<CombinedConnectionData> Mappeddetails { get; set; }
        public ObservableCollection<CombinedConnectionData> ProfileCombinationResults { get; set; }
        private ObservableCollection<CombinedConnectionData> _allIntersections { get; set; }
        private const string ColumnKeywords = "COL|COLUMN";

        private Events _teklaEvents;

        private string DefaultReportName = "ConnectionManagerReport.xlsx";

        private Reports _reports = new Reports();

        private string ReportPath = string.Empty;

        public ObservableCollection<int> ConnectionList { get; set; }
     = new ObservableCollection<int> { 141, 143, 144, 146, 185 };

        public ObservableCollection<string> AttributeList { get; set; }
            = new ObservableCollection<string> { "standard", "A1", "A2", "A3" };

        //Update selecetd
        public ObservableCollection<CombinedConnectionData> SelectedIntersections { get; set; }
    = new ObservableCollection<CombinedConnectionData>();
        #endregion

        public MainWindow()
        {
            InitializeComponent();

            _model = new Model();

            if (!_model.GetConnectionStatus())
            {
                MessageBox.Show(lblStatus.Text);
                lblStatus.Text = "Tekla model is not open.";
                Environment.Exit(0);
                return;
            }

            IntersectionResults = new ObservableCollection<CombinedConnectionData>();
            ProfileCombinationResults = new ObservableCollection<CombinedConnectionData>();

            dgIntersections.ItemsSource = IntersectionResults;
            dgProfiles.ItemsSource = ProfileCombinationResults;

            Loadjsonnumber();

            DataContext = this;

            this.Closing += Form1_FormClosing;

            ReportPath = new Model().Getreports(DefaultReportName);
        }

        #region Scan model according to User option selection
        private async void BtnScan_Click(object sender, RoutedEventArgs e)
        {
            txtAttributeFile.Text = "standard";

            bool scanSelection = Selectedonly.IsChecked == true;
            bool is143Map = chk143Map.IsChecked == true;

            IntersectionResults.Clear();
            ProfileCombinationResults.Clear();

            lblStatus.Text = scanSelection
                ? "Scanning Selected members..."
                : "Scanning Full model...";

            string connectionNumber = cmbConnectionNumber.Text?.Trim();
            Getloadjson(connectionNumber);

            try
            {
                var result = await System.Threading.Tasks.Task.Run(() =>
                {
                    var beamInfo = MEMBERINFO.ExtractSelectedBeams(scanSelection);

                    ObservableCollection<CombinedConnectionData> combineds = new ObservableCollection<CombinedConnectionData>();

                    if(is143Map)
                    {
                        var comparers = new Three_Beam_Junction();
                        comparers.CompareBeams(beamInfo);

                        foreach (var item in comparers.results)
                        {
                            combineds.Add(item);
                        }

                        var comparer = new CombinedConnectionData_Mapping();
                        comparer.CompareBeams(beamInfo);

                        foreach (var item in comparer.results)
                        {
                            combineds.Add(item);
                        }

                        combineds = FilterBeamConnections(combineds);
                    }
                    else
                    {
                        var comparer = new CombinedConnectionData_Mapping();
                        comparer.CompareBeams(beamInfo);

                        foreach (var item in comparer.results)
                        {
                            combineds.Add(item);
                        }
                    }

                    var profileList = BuildUniqueCombinationList(combineds.ToList());

                    return (combineds, profileList);
                });

                IntersectionResults = result.combineds;
                _allIntersections = IntersectionResults;
                Mappeddetails = IntersectionResults;


                ConnectionList.Clear();

                foreach (var c in Jsonloading.GetAllConnectionNumbers()
                    .Distinct()
                    .OrderBy(x => int.TryParse(x, out var n) ? n : int.MaxValue))
                {
                    ConnectionList.Add(int.Parse(c));
                }

                ProfileCombinationResults.Clear();
                foreach (var item in result.profileList)
                    ProfileCombinationResults.Add(item);

                PopulateFilters();

                dgIntersections.ItemsSource = null;
                dgIntersections.ItemsSource = IntersectionResults;
                CollectionViewSource.GetDefaultView(dgIntersections.ItemsSource).Refresh();

                lblStatus.Text = IntersectionResults.Count > 0
                    ? "Scanning completed. Intersections found."
                    : "Scanning completed. No intersections found.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Scan failed: {ex.Message}");
                lblStatus.Text = "Error during scanning.";
            }
        }

        // PROFILE BUILD
        private List<CombinedConnectionData> BuildUniqueCombinationList(List<CombinedConnectionData> results)
        {
            Dictionary<string, CombinedConnectionData> grouped = new Dictionary<string, CombinedConnectionData>();
            bool is143Map = false;

            Application.Current.Dispatcher.Invoke(() =>
            {
                is143Map = chk143Map.IsChecked == true;
            });

            if (is143Map)
            {
                foreach (var item in results)
                {
                    if (item.PrimaryBeam == null || item.SecondaryBeam == null || item.SecondaryBeamT == null || item.SecondaryBeamT == null)
                        continue;

                    string key = $"{item.Type}|{item.ProfileA}|{item.ProfileB}|{item.ProfileC}";

                    if (!grouped.ContainsKey(key))
                    {
                        grouped[key] = new CombinedConnectionData
                        {
                            Type = item.Type,
                            ProfileA = item.ProfileA,
                            ProfileB = item.ProfileB,
                            ProfileC = item.ProfileC,
                            Quantity = 0,
                            ConnectionNumber = item.ConnectionNumber,
                            AttributeSaveAs = item.AttributeSaveAs
                        };
                    }

                    grouped[key].Quantity++;
                }
            }
            else
            {
                foreach (var item in results)
                {
                    if (item.PrimaryBeam == null || item.SecondaryBeam == null)
                        continue;

                    string key = $"{item.Type}|{item.ProfileA}|{item.ProfileB}";

                    if (!grouped.ContainsKey(key))
                    {
                        grouped[key] = new CombinedConnectionData
                        {
                            Type = item.Type,
                            ProfileA = item.ProfileA,
                            ProfileB = item.ProfileB,
                            Quantity = 0,
                            ConnectionNumber = item.ConnectionNumber,
                            AttributeSaveAs = item.AttributeSaveAs
                        };
                    }

                    grouped[key].Quantity++;
                }
            }
            

            return grouped.Values
                .OrderBy(x => x.Type == "Beam-Beam")
                .ThenByDescending(x => x.Quantity)
                .ToList();
        }

        private void Chk143Map_Changed(object sender, RoutedEventArgs e)
        {
            if (chk143Map.IsChecked == true)
            {
                colProfileC.Visibility = Visibility.Visible;
                colProfileCP.Visibility = Visibility.Visible;
                colProfileCPD.Visibility = Visibility.Visible;
                colProfileCD.Visibility = Visibility.Visible;
                Secondaryguid.Visibility = Visibility.Visible;
                SecondaryguidD.Visibility = Visibility.Visible;
            }
            else
            {
                colProfileC.Visibility = Visibility.Collapsed;
                colProfileCP.Visibility = Visibility.Collapsed;
                colProfileCPD.Visibility = Visibility.Collapsed;
                colProfileCD.Visibility = Visibility.Collapsed;
                Secondaryguid.Visibility = Visibility.Collapsed;
                SecondaryguidD.Visibility = Visibility.Collapsed;
            }
        }
        #endregion

        #region Action

        #region Insert
        private async void btnInsert_Click(object sender, RoutedEventArgs e)
        {
            var exportData = (dgIntersections.ItemsSource as IEnumerable<CombinedConnectionData>)?.ToList();

            if (exportData == null || exportData.Count == 0)
            {
                lblStatus.Text = "Scan first.";
                return;
            }

            if (!int.TryParse(cmbConnectionNumber.Text, out int connectionNumber))
            {
                lblStatus.Text = "Invalid connection number";
                return;
            }

            lblStatus.Text = "Starting connection process...";

            // Run in background thread
            await System.Threading.Tasks.Task.Run(() => ApplyConnections(exportData));

            // Back on UI thread automatically
            dgIntersections.ItemsSource = IntersectionResults;
            dgIntersections.Items.Refresh();

            lblStatus.Text = "Done.";
        }

        public void ApplyConnections(List<CombinedConnectionData> connections)
        {
            var progressBar = new Tekla.Structures.Model.Operations.Operation.ProgressBar();

            int total = connections.Count;

            int totalInserted = 0;
            int totalSkipped = 0;

            progressBar.Display(
                100,
                "Please wait...",
                "Connection_Applying...",
                "Cancel",
                "Processing........");

            int index = 0;
            string connectionAppliedStatus = string.Empty;

            foreach (var conn in connections)
            {
                try
                {
                    index++;

                    if (index % 10 == 0)
                    {
                        if (progressBar.Canceled())
                            break;

                        progressBar.SetProgress(index.ToString(), 100 * index / total);
                    }

                    if (conn.PrimaryBeam == null || conn.SecondaryBeam == null)
                        continue;

                    int connectionNumber = conn.ConnectionNumber;
                    string attributeFile = conn.AttributeSaveAs;

                    int inserted = 0;
                    int skipped = 0;

                    var primary = GetBeam(conn.PrimaryGuid);
                    var secondary = GetBeam(conn.SecondaryGuid);

                    if (primary == null || secondary == null)
                        continue;

                    // UI update
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        lblStatus.Text =
                            $"Applying connection... Primary: {primary.Name}, Secondary: {secondary.Name}";
                    });

                    IntersectionMapping.Connection_Insert(
                        conn,
                        connectionNumber,
                        attributeFile,
                        out connectionAppliedStatus,
                        ref inserted,
                        ref skipped);

                    totalInserted += inserted;
                    totalSkipped += skipped;

                    // UI update
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        lblStatus.Text =
                            $"Applied connection... Primary: {primary.Name}, Secondary: {secondary.Name}";
                    });
                }
                catch (Exception ex)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        lblStatus.Text = $"Error at index {index}: {ex.Message}";
                    });
                }
            }

            progressBar.Close();

            new Model().CommitChanges();

            Application.Current.Dispatcher.Invoke(() =>
            {
                lblStatus.Text =
                    $"Completed. Inserted: {totalInserted}, Skipped: {totalSkipped}";
            });
        }

        #endregion

        #region Bulk Apply
        private void Bulkprofile()
        {
            if (!int.TryParse(cmbConnectionNumber.Text, out int connectionNumber))
            {
                lblStatus.Text = "Enter valid connection number";
                lblStatus.Background = Brushes.LightCoral;
                return;
            }

            string attributeFile = txtAttributeFile.Text.Trim();

            if (string.IsNullOrWhiteSpace(attributeFile))
            {
                lblStatus.Text = "Enter valid attribute";
                lblStatus.Background = Brushes.LightCoral;
                return;
            }

            var visibleItems = dgProfiles.ItemsSource as IEnumerable<CombinedConnectionData>;

            if (visibleItems == null || !visibleItems.Any())
            {
                lblStatus.Text = "No data available";
                lblStatus.Background = Brushes.LightCoral;
                return;
            }

            //Check if already applied
            bool alreadyExists = visibleItems.All(x =>
                x.AttributeSaveAs == attributeFile &&
                x.ConnectionNumber == connectionNumber);

            if (alreadyExists)
            {
                lblStatus.Text = "Attributes and Connection already applied to all rows.";
                return;
            }
            // Safe list update
            if (!ConnectionList.Contains(connectionNumber))
                ConnectionList.Add(connectionNumber);

            if (!AttributeList.Contains(attributeFile))
                AttributeList.Add(attributeFile);



            // Apply values (optimized)
            foreach (var item in visibleItems)
            {
                if (item.ConnectionNumber != connectionNumber)
                    item.ConnectionNumber = connectionNumber;

                if (item.AttributeSaveAs != attributeFile)
                    item.AttributeSaveAs = attributeFile;
            }

            dgProfiles.Items.Refresh();

            lblStatus.Text = $"Updated Profile {connectionNumber} and '{attributeFile}' to {ProfileCombinationResults.Count()} rows.";
        }

        private void BulkConnections()
        {
            if (!int.TryParse(cmbConnectionNumber.Text, out int connectionNumber))
            {
                lblStatus.Text = "Enter valid connection number";
                lblStatus.Background = Brushes.LightCoral;
                return;
            }

            string attributeFile = txtAttributeFile.Text.Trim();

            if (string.IsNullOrWhiteSpace(attributeFile))
            {
                lblStatus.Text = "Enter valid attribute";
                lblStatus.Background = Brushes.LightCoral;
                return;
            }

            var visibleItems = dgIntersections.Items
                .Cast<CombinedConnectionData>()
                .ToList();

            if (!visibleItems.Any())
            {
                lblStatus.Text = "No data available";
                lblStatus.Background = Brushes.LightCoral;
                return;
            }

            bool alreadyExists = visibleItems.All(x =>
                x.AttributeSaveAs == attributeFile &&
                x.ConnectionNumber == connectionNumber);

            if (alreadyExists)
            {
                lblStatus.Text = "Already applied to all visible rows.";
                return;
            }

            foreach (var item in visibleItems)
            {
                item.ConnectionNumber = connectionNumber;
                item.AttributeSaveAs = attributeFile;
            }

            // rebuild connection list properly
            var newConnections = visibleItems
                .Select(x => x.ConnectionNumber)
                .Where(x => x != 0)
                .Distinct()
                .ToList();

            // rebuild connection list properly
            var newConnectionsattrubutes = visibleItems
                .Select(x => x.AttributeSaveAs)
                .Where(x => x != null)
                .Distinct()
                .ToList();

            foreach (var c in newConnections.Distinct())
            {
                ConnectionList.Add(c);
            }

            foreach (var a in newConnectionsattrubutes.Distinct())
            {
                AttributeList.Add(a);
            }

            lblStatus.Text = $"Updated {visibleItems.Count} visible rows.";

            dgIntersections.Items.Refresh(); // optional fallback
        }
        private void btnBulkApply_Click(object sender, RoutedEventArgs e)
        {
            if (Bulkprofiletab.IsSelected)
            {
                Bulkprofile();
            }
            else if (BulkConnection.IsSelected)
            {
                BulkConnections();
            }
        }
        #endregion

        #region Update selected
        private async void btnUpdateSelected_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = IntersectionResults
                .Cast<CombinedConnectionData>()
                .ToList();


            if (selectedItems.Count == 0)
            {
                lblStatus.Text = "Please select rows to update.";
                return;
            }

            lblStatus.Text = "Connection updating started.....";

            try
            {
                await System.Threading.Tasks.Task.Run(() => RunUpdateProcess(selectedItems));
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Error: {ex.Message}";
                return;
            }
            finally
            {
                
            }

            lblStatus.Text = "Connection updating completed.....";
        }
        #endregion

        #region Supporting methods for update
        // UPDATE

        private void RunUpdateProcess(List<CombinedConnectionData> itemsToUpdate)
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                // Background work (NO UI access here)
                string result = UpdateConnectionsInModel(itemsToUpdate);
                UpdateConnectionStatusesFromModel();

                // UI update MUST be on Dispatcher
                Application.Current.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() =>
                    {
                        dgIntersections.Items.Refresh();
                        lblStatus.Text = result;
                    }));
            });
        }

        public string UpdateConnectionsInModel(List<CombinedConnectionData> itemsToUpdate)
        {
            Model model = new Model();

            int successCount = 0;
            int failureCount = 0;

            foreach (var data in itemsToUpdate)
            {
                try
                {
                    if (string.IsNullOrEmpty(data.ComponentGuid))
                        continue;

                    var identifier = new Identifier(new Guid(data.ComponentGuid));
                    var existingConn = new Connection { Identifier = identifier };

                    if (existingConn.Select())
                        existingConn.Delete();

                    data.ComponentGuid = null;

                    if (IntersectionMapping.InsertConnection(data, data.ConnectionNumber, data.AttributeSaveAs))
                        successCount++;
                    else
                        failureCount++;
                }
                catch
                {
                    failureCount++;
                }
            }

            model.CommitChanges();

            return $"Updated: {successCount}, Failed: {failureCount}";
        }

        // STATUS UPDATE
        private void UpdateConnectionStatusesFromModel()
        {
            foreach (var data in IntersectionResults)
            {
                if (string.IsNullOrEmpty(data.ComponentGuid))
                    continue;

                try
                {
                    var identifier = new Identifier(new Guid(data.ComponentGuid));
                    var obj = _model.SelectModelObject(identifier);

                    if (obj is Connection connection)
                        data.TeklaStatus = connection.Status;
                }
                catch
                {
                    data.ComponentGuid = null;
                }
            }
        }
        #endregion

        #endregion

        #region ComboBox and Filters
        private bool _isUpdatingFilters = false;

        #region Populate Filters

        private void PopulateFilters()
        {
            try
            {
                if (IntersectionResults == null || !IntersectionResults.Any())
                    return;

                // Store original data
                _allIntersections = new ObservableCollection<CombinedConnectionData>(
                    IntersectionResults.ToList());

                _isUpdatingFilters = true;

                PopulatePrimaryFilter();
                PopulateSecondaryFilterLeft();
                PopulateSecondaryFilterRight();
                PopulateSecondaryFilterMid();
                PopulateRemarksFilter();

                _isUpdatingFilters = false;

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        #endregion

        #region Helper Methods

        private IEnumerable<CombinedConnectionData> GetFilteredQuery(
            bool includePrimary = true,
            bool includeLeft = true,
            bool includeRight = true,
            bool includeMiddle = true,
            bool includeRemarks = false)
        {
            IEnumerable<CombinedConnectionData> query = _allIntersections;

            string primary = cmbPrimary.SelectedItem as string;
            string left = cmbSecondaryLeft.SelectedItem as string;
            string right = cmbSecondaryRight.SelectedItem as string;
            string middle = cmbMiddle.SelectedItem as string;
            string remarks = cmbRemarks.SelectedItem as string;

            if (includePrimary &&
                !string.IsNullOrWhiteSpace(primary) &&
                primary != "All")
            {
                query = query.Where(x => x.ProfileA == primary);
            }

            if (includeLeft &&
                !string.IsNullOrWhiteSpace(left) &&
                left != "All")
            {
                query = query.Where(x => x.ProfileB == left);
            }

            if (includeRight &&
                !string.IsNullOrWhiteSpace(right) &&
                right != "All")
            {
                query = query.Where(x => x.ProfileC == right);
            }

            if (includeMiddle &&
                !string.IsNullOrWhiteSpace(middle) &&
                middle != "All")
            {
                query = query.Where(x => x.ProfileD == middle);
            }

            if (includeRemarks &&
                !string.IsNullOrWhiteSpace(remarks) &&
                remarks != "All")
            {
                query = query.Where(x => x.Type == remarks);
            }

            return query;
        }

        private void SetComboItems(
            ComboBox combo,
            List<string> items)
        {
            string previous = combo.SelectedItem as string;

            items.Insert(0, "All");

            combo.ItemsSource = items;

            if (!string.IsNullOrWhiteSpace(previous) &&
                items.Contains(previous))
            {
                combo.SelectedItem = previous;
            }
            else
            {
                combo.SelectedIndex = 0;
            }
        }

        #endregion

        #region Populate Combo Filters

        private void PopulatePrimaryFilter()
        {
            var items = _allIntersections
                .Where(x => !string.IsNullOrWhiteSpace(x.ProfileA))
                .Select(x => x.ProfileA)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            SetComboItems(cmbPrimary, items);
        }

        private void PopulateSecondaryFilterLeft()
        {
            var items = GetFilteredQuery(
                    includePrimary: true,
                    includeLeft: false,
                    includeRight: false,
                    includeMiddle: false)
                .Where(x => !string.IsNullOrWhiteSpace(x.ProfileB))
                .Select(x => x.ProfileB)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            SetComboItems(cmbSecondaryLeft, items);
        }

        private void PopulateSecondaryFilterRight()
        {
            var items = GetFilteredQuery(
                    includePrimary: true,
                    includeLeft: true,
                    includeRight: false,
                    includeMiddle: false)
                .Where(x => !string.IsNullOrWhiteSpace(x.ProfileC))
                .Select(x => x.ProfileC)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            SetComboItems(cmbSecondaryRight, items);
        }

        private void PopulateSecondaryFilterMid()
        {
            var items = GetFilteredQuery(
                    includePrimary: true,
                    includeLeft: true,
                    includeRight: true,
                    includeMiddle: false)
                .Where(x => !string.IsNullOrWhiteSpace(x.ProfileD))
                .Select(x => x.ProfileD)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            SetComboItems(cmbMiddle, items);
        }

        private void PopulateRemarksFilter()
        {
            var items = GetFilteredQuery(
                    includePrimary: true,
                    includeLeft: true,
                    includeRight: true,
                    includeMiddle: true)
                .Where(x => !string.IsNullOrWhiteSpace(x.Type))
                .Select(x => x.Type)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            SetComboItems(cmbRemarks, items);
        }

        #endregion

        #region Apply Final Filters

        private void ApplyFilters()
        {
            try
            {
                if (_allIntersections == null || !_allIntersections.Any())
                    return;

                var filtered = GetFilteredQuery(
                        includePrimary: true,
                        includeLeft: true,
                        includeRight: true,
                        includeMiddle: true,
                        includeRemarks: true)
                    .ToList();

                IntersectionResults =
                    new ObservableCollection<CombinedConnectionData>(filtered);

                dgIntersections.ItemsSource = IntersectionResults;

                CollectionViewSource
                    .GetDefaultView(dgIntersections.ItemsSource)
                    ?.Refresh();

                lblStatus.Text =
                    $"Displaying {filtered.Count} of {_allIntersections.Count} total intersections.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        #endregion

        #region Combo Selection Changed

        private void cmbPrimary_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFilters)
                return;

            _isUpdatingFilters = true;

            PopulateSecondaryFilterLeft();
            PopulateSecondaryFilterRight();
            PopulateSecondaryFilterMid();
            PopulateRemarksFilter();

            _isUpdatingFilters = false;

            ApplyFilters();
        }

        private void cmbSecondaryLeft_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFilters)
                return;

            _isUpdatingFilters = true;

            PopulateSecondaryFilterRight();
            PopulateSecondaryFilterMid();
            PopulateRemarksFilter();

            _isUpdatingFilters = false;

            ApplyFilters();
        }

        private void cmbSecondaryRight_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFilters)
                return;

            _isUpdatingFilters = true;

            PopulateSecondaryFilterMid();
            PopulateRemarksFilter();

            _isUpdatingFilters = false;

            ApplyFilters();
        }

        private void cmbMiddle_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFilters)
                return;

            _isUpdatingFilters = true;

            PopulateRemarksFilter();

            _isUpdatingFilters = false;

            ApplyFilters();
        }

        private void cmbRemarks_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFilters)
                return;

            ApplyFilters();
        }

        #endregion

        #endregion

        #region Reports buttons rpt
        //Show No end connection
        private void btnToggleIDs_Click(object sender, RoutedEventArgs e)
        {
            string Reportname = @"EndConnectionReport.csv";
            string modelpath = new Model().GetInfo().ModelPath;
            string filePath = Path.Combine(modelpath, "Reports", Reportname);
            bool scanSelection = false;
            if (Full.IsChecked == true)
            {
                lblStatus.Text = "Scanning Full model...";
                scanSelection = false;
            }
            else if (Selectedonly.IsChecked == true)
            {
                lblStatus.Text = "Scanning Selected members...";
                scanSelection = true;
            }

            var results = EndConnectionDetector.ExtractSelectedBeams(scanSelection);
            if (results.Count > 0)
            {
                // Export CSV once
                EndConnectionDetector.ExportEndConnectionReport(results, filePath);
                lblStatus.Text = "Connection reports exported";

                // Display report inside Tekla
                Tekla.Structures.Model.Operations.Operation.DisplayReport(filePath);
            }
            else
            {
                lblStatus.Text = "No connection reports exported";
            }
        }

        //Show Reports
        private void btnToggleXYZ_Click(object sender, RoutedEventArgs e)
        {
            var csvfilpath = new Model().Getreports("Beam_design.csv");

            if (File.Exists(csvfilpath))
            {
                File.Delete(csvfilpath);
            }

            try
            {
                if (IntersectionResults.Count > 0)
                {
                    ExportDesigns_Combined(csvfilpath);

                    // Display report inside Tekla
                    Tekla.Structures.Model.Operations.Operation.DisplayReport(csvfilpath);
                }

            }
            catch
            {

            }
        }

        public void ExportDesigns_Combined(string filePath)
        {
            if (Mappeddetails == null || Mappeddetails.Count == 0)
            {
                lblStatus.Text = "No report data found....";
                return;
            }

            try
            {
                using (var writer = new StreamWriter(filePath))
                {
                    //UNIFIED HEADER
                    string header =
                        "SL.NO".PadRight(6) + "," +
                        "Role".PadRight(10) + "," +
                        "Grid".PadRight(45) + "," +
                        "Name".PadRight(20) + "," +
                        "Profile".PadRight(20) + "," +
                        "GUID".PadRight(45) + "," +
                        "Member_type".PadRight(35) + "," +
                        "Connecting_side".PadRight(35) + "," +
                        "TOP ELEVATION".PadRight(35) + "," +
                        "BOTTOM ELEVATION".PadRight(35) + "," +
                        "Length".PadRight(35) + "," +
                        "Remarks".PadRight(20);


                    writer.WriteLine("Beam Connection Report (2 & 3 Junction)");
                    writer.WriteLine(header);
                    writer.WriteLine("=====================================");
                    writer.WriteLine();
                    writer.WriteLine();

                    int serialNo = 1;

                    foreach (var pair in Mappeddetails)
                    {
                        if (pair?.PrimaryBeam == null)
                            continue;

                        var primary = pair.PrimaryBeam;
                        var left = pair.SecondaryBeam;
                        var right = pair.SecondaryBeamT;
                        var center = pair.SecondaryBeamB;

                        string comment = GetSafe(primary._beam?.Name) == "COLUMN"
                            ? "Column connection"
                            : "Beam connection";

                        string Membertype = GetSafe(left._beam?.Name).Contains("BRACE")
                            ? "BRACE connection"
                            : "Beam connection";

                        int secondaryCount = 0;

                        if (left != null) secondaryCount++;
                        if (right != null) secondaryCount++;
                        if (center != null) secondaryCount++;

                        // Must have primary + at least 1 secondary
                        if (primary == null || secondaryCount < 1)
                        {
                            continue;
                        }

                        // PRIMARY
                        WriteRow(writer,
                            serialNo,
                            "PRIMARY",
                            primary,
                            pair.FlWE,
                            pair.connectionsideLeft,
                            comment);

                        // LEFT / SECONDARY
                        if (left != null)
                        {
                            WriteRow(writer,
                                0,
                                right == null ? "SECONDARY" : "LEFT",
                                left,
                                Membertype,
                                "BRACE1",
                                comment);
                        }

                        // RIGHT
                        if (right != null)
                        {
                            WriteRow(writer,
                                0,
                                "RIGHT",
                                right,
                                Membertype,
                                "BRACE2",
                                comment);
                        }

                        // CENTER (if exists)
                        if (center != null)
                        {
                            WriteRow(writer,
                                0,
                                "CENTER",
                                center,
                                Membertype,
                                "BRACE3",
                                comment);
                        }

                        writer.WriteLine();
                        serialNo++;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to export CSV: {ex.Message}");
            }
        }

        private void WriteRow(
    StreamWriter writer,
    int serialNo,
    string role,
    Design d,
    string flwe,
    string side,
    string comment)
        {
            if (d == null) return;

            writer.WriteLine(
                $"{serialNo.ToString().PadRight(6)}," +
                $"{Safe(role).PadRight(10)}," +
                $"{Safe(d.Grid).PadRight(45)}," +
                $"{Safe(d.Name).PadRight(20)}," +
                $"{Safe(d.Profile).PadRight(20)}," +
                $"{("GUID: " + Safe(d.Guid)).PadRight(45)}," +
                $"{Safe(flwe).PadRight(35)}," +
                $"{Safe(side).PadRight(35)}," +
                $"{Safe(d.TOE).PadRight(35)}," +
                $"{Safe(d.BOE).PadRight(35)}," +
                $"{Safe(d.Length).PadRight(35)}," +
                $"{Safe(comment).PadRight(20)}"
            );
        }

        private string Safe(object value)
        {
            return value?.ToString() ?? string.Empty;
        }

        private string GetSafe(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value;
        }

        private ObservableCollection<CombinedConnectionData> FilterBeamConnections(
    IEnumerable<CombinedConnectionData> source)
        {
            var result = new ObservableCollection<CombinedConnectionData>();

            // Step 1: Collect GUIDs from all 3-beam junctions
            var threeBeamGuids = new HashSet<string>();

            foreach (var item in source)
            {
                if (item.PrimaryBeam != null &&
                    item.SecondaryBeam != null &&
                    item.SecondaryBeamT != null)
                {
                    threeBeamGuids.Add(item.PrimaryBeam.Guid);
                    threeBeamGuids.Add(item.SecondaryBeam.Guid);
                    threeBeamGuids.Add(item.SecondaryBeamT.Guid);
                }
            }

            // Step 2: Filter list
            foreach (var item in source)
            {
                bool isThreeBeam =
                    item.PrimaryBeam != null &&
                    item.SecondaryBeam != null &&
                    item.SecondaryBeamT != null;

                if (isThreeBeam)
                {
                    result.Add(item);
                    continue;
                }

                // 2-beam case
                bool existsInThreeBeam =
                    threeBeamGuids.Contains(item.PrimaryBeam?.Guid) &&
                    threeBeamGuids.Contains(item.SecondaryBeam?.Guid);

                if (!existsInThreeBeam)
                {
                    result.Add(item);
                }
            }

            return result;
        }

        #endregion

        #region Datagriview1
        private void dgProfiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Prevent freeze when editing ComboBox
            if (dgProfiles.IsKeyboardFocusWithin && dgProfiles.CurrentColumn is DataGridTemplateColumn)
                return;

            var selected = dgProfiles.SelectedItem as CombinedConnectionData;
            if (selected == null) return;

            var selector = new TSMUI.ModelObjectSelector();
            var objectsToSelect = new ArrayList();

            foreach (var inter in IntersectionResults)
            {
                bool match =
                    (inter.ProfileA == selected.ProfileA && inter.ProfileB == selected.ProfileB) ||
                    (inter.ProfileA == selected.ProfileB && inter.ProfileB == selected.ProfileA);

                if (!match) continue;

                if (string.IsNullOrEmpty(inter.PrimaryGuid) || string.IsNullOrEmpty(inter.SecondaryGuid))
                    continue;

                var primary = _model.SelectModelObject(new Identifier(new Guid(inter.PrimaryGuid))) as Part;
                var secondary = _model.SelectModelObject(new Identifier(new Guid(inter.SecondaryGuid))) as Part;

                if (primary != null) objectsToSelect.Add(primary);
                if (secondary != null) objectsToSelect.Add(secondary);
            }

            if (objectsToSelect.Count > 0)
                selector.Select(objectsToSelect);
        }
        #endregion

        #region Datagridview2

        private void dgIntersections_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFromModel)
                return;

            var selectedItems = dgIntersections.SelectedItems
                .Cast<CombinedConnectionData>()
                .ToList();

            var selector = new TSMUI.ModelObjectSelector();
            var objectsToSelect = new ArrayList();

            foreach (var item in selectedItems)
            {
                var primary = _model.SelectModelObject(
                    new Identifier(item.PrimaryGuid)) as Part;

                var secondary = _model.SelectModelObject(
                    new Identifier(item.SecondaryGuid)) as Part;

                if(!string.IsNullOrEmpty(item.SecondaryGuidT))
                {
                    var T = _model.SelectModelObject(
                    new Identifier(item.SecondaryGuidT)) as Part;
                    if (T != null) objectsToSelect.Add(T);
                }

                if (primary != null) objectsToSelect.Add(primary);
                if (secondary != null) objectsToSelect.Add(secondary);
            }

            if (objectsToSelect.Count > 0)
                selector.Select(objectsToSelect);

            lblStatus.Text = $"Selected: {selectedItems.Count}";
        }

        private void dgIntersections_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            _isUpdatingFromModel = false;
        }

        private void dgIntersections_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            _isUpdatingFromModel = false;
        }
        #endregion

        #region Supporting Tekla and Form
        private void Form1_FormClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _teklaEvents?.UnRegister();
        }
        #endregion

        #region Reports save and load
        private void BtnSaveReport_Click(object sender, RoutedEventArgs e)
        {
            if (Profilereport.IsChecked == true)
            {
                DefaultReportName = "ConnectionManagerReport.xlsx";

            }
            else if (Connectionreport.IsChecked == true)
            {
                DefaultReportName = "Connection_Applied_Report.xlsx";
            }

            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                FileName = DefaultReportName,
                InitialDirectory = Path.Combine(new Model().GetInfo().ModelPath, "Reports")
            };

            if (sfd.ShowDialog() == true)
            {
                if (Profilereport.IsChecked == true)
                {
                    Reports.SaveProfileReport(sfd.FileName, ProfileCombinationResults.ToList());
                }
                else if (Connectionreport.IsChecked == true)
                {
                    Reports.SaveConnectionReport(sfd.FileName, IntersectionResults.ToList());
                }
            }
        }

        private void BtnLoadReport_Click(object sender, RoutedEventArgs e)
        {
            if (Profilereport.IsChecked == true)
            {
                DefaultReportName = "ConnectionManagerReport.xlsx";
            }
            else if (Connectionreport.IsChecked == true)
            {
                DefaultReportName = "Connection_Applied_Report.xlsx";
            }

            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                FileName = DefaultReportName,
                InitialDirectory = Path.Combine(new Model().GetInfo().ModelPath, "Reports")
            };

            if (ofd.ShowDialog() != true)
                return;

            ObservableCollection<CombinedConnectionData> data;

            if (Connectionreport.IsChecked == true)
            {
                data = Reports.LoadConnectionReport(ofd.FileName);

                IntersectionResults.Clear();
                foreach (var item in data)
                    IntersectionResults.Add(item);

                // rebuild connection list properly
                var newConnections = data
                    .Select(x => x.ConnectionNumber)
                    .Where(x => x != 0)
                    .Distinct()
                    .ToList();

                // rebuild connection list properly
                var newConnectionsattrubutes = data
                    .Select(x => x.AttributeSaveAs)
                    .Where(x => x != null)
                    .Distinct()
                    .ToList();

                foreach (var c in newConnections.Distinct())
                {
                    ConnectionList.Add(c);
                }

                foreach (var a in newConnectionsattrubutes.Distinct())
                {
                    AttributeList.Add(a);
                }

                _allIntersections = IntersectionResults;

            }
            else
            {
                data = _reports.LoadProfileReportWPF(ofd.FileName);

                ProfileCombinationResults.Clear();
                foreach (var item in data)
                    ProfileCombinationResults.Add(item);

                // rebuild connection list properly
                var newConnections = data
                    .Select(x => x.ConnectionNumber)
                    .Where(x => x != 0)
                    .Distinct()
                    .ToList();

                // rebuild connection list properly
                var newConnectionsattrubutes = data
                    .Select(x => x.AttributeSaveAs)
                    .Where(x => x != null)
                    .Distinct()
                    .ToList();

                foreach (var c in newConnections.Distinct())
                {
                    ConnectionList.Add(c);
                }

                foreach (var a in newConnectionsattrubutes.Distinct())
                {
                    AttributeList.Add(a);
                }
                _allIntersections = IntersectionResults;
            }

            PopulateFilters();

          
            lblStatus.Text = "Report loading completed";
        }
        #endregion

        #region Helpers
        private static Beam GetBeam(string guid)
        {
            var moe = new Tekla.Structures.Model.UI.ModelObjectSelector().GetSelectedObjects();

            while (moe.MoveNext())
            {
                if (moe.Current is Beam beam &&
                    beam.Identifier.GUID.ToString().Equals(guid, StringComparison.OrdinalIgnoreCase))
                {
                    return beam;
                }
            }

            return null;
        }
        #endregion

        #region Json read
        private void Getloadjson(string connectionNumber)
        {
            if (txtAttributeFile == null)
                return;



            if (string.IsNullOrEmpty(connectionNumber))
                return;

            var files = Jsonloading.GetJsonFilesByConnection(connectionNumber);

            txtAttributeFile.ItemsSource = null;

            if (files != null && files.Length > 0)
            {
                txtAttributeFile.ItemsSource = files;
                txtAttributeFile.SelectedIndex = 0;
            }
        }

        private void cmbConnectionNumber_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbConnectionNumber.SelectedItem == null)
                return;

            Loadjsonnumber();
            string connectionNumber = cmbConnectionNumber.SelectedItem.ToString();

            Getloadjson(connectionNumber);
        }

        private void Loadjsonnumber()
        {
            cmbConnectionNumber.ItemsSource =
                Jsonloading.GetAllConnectionNumbers()
                    .OrderBy(x => int.TryParse(x, out var n) ? n : int.MaxValue).ToHashSet()
                    .ToList();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Loadjsonnumber();
        }
        #endregion
    }
}