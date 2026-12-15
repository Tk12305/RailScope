using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Drawing.Text; // Ensure this is included
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RailScope
{
    public partial class Form1 : Form
    {

       
        private readonly RailwayDataService _railwayDataService = new();

        public Form1()
        {
            InitializeComponent();
        }

        // --- Station Search (Now uses the specialized structured wrapper) ---
        private async void btnSearchStations_Click(object? sender, EventArgs e)
        {
            // --- Input Validation Check ---
            string stationQuery = txtStation.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(stationQuery))
            {
                txtResults.Text = "Please enter a station name or CRS code to search.";
                return; // Exit the method immediately if the input is empty
            }

            // NEW: Disable input while searching is running
            txtStation.Enabled = false;
            // --- End Input Validation Check ---

            // Use the new wrapper and pass a lambda function (Action) that defines what to do with the results.
            await RunStationSearchAsync(stations =>
            {
                // Clear any previous station selection when a new search starts
                cbStations.SelectedIndex = -1;

                if (stations != null && stations.Count > 0)
                {
                    // Use a ListAdapter to display Name and store CRS code
                    var stationList = new List<StationInfo>(stations);
                    cbStations.DataSource = stationList;

                    // Set the DisplayMember (what the user sees) and ValueMember (what the code uses)
                    cbStations.DisplayMember = "Name";
                    cbStations.ValueMember = "Crs";
                }
                else
                {
                    // If no stations are found, clear the ComboBox
                    cbStations.Items.Clear();
                    txtResults.Text = "No station matches were returned. Try a different name or CRS code.";
                }
            });
        }
        private void ColorCodeServiceStatus()
        {
            // Ensure the grid has data before trying to process rows
            if (dvgDepartures.DataSource is not IList departures)
            {
                return;
            }

            // Iterate over every row in the DataGridView
            for (int i = 0; i < dvgDepartures.Rows.Count; i++)
            {
                // Skip the header row, if it exists
                if (dvgDepartures.Rows[i].IsNewRow) continue;

                // The 'Status' column is accessed by its Name property
                DataGridViewCell statusCell = dvgDepartures.Rows[i].Cells["Status"];
                string statusText = statusCell.Value?.ToString() ?? string.Empty;

                System.Drawing.Color statusColor;

                // Use ToLowerInvariant for reliable case-insensitive comparison
                switch (statusText.ToLowerInvariant())
                {
                    // --- PRIORITY 1: Critical Statuses (RED/AMBER) ---

                    // RED: Cancelled
                    case "cancelled":
                        statusColor = System.Drawing.Color.Red;
                        break;

                    // AMBER: Delayed (We check for the delay phrase first)
                    case "delayed — no estimate":
                        statusColor = System.Drawing.Color.Orange;
                        break;

                    // --- PRIORITY 2: Specific States (BLUE/GREEN) ---

                    // BLUE: Expected (Forecasted arrival/departure)
                    // Note: We use the specific string from the API if possible, or the general term.
                    case "forecast":
                        statusColor = System.Drawing.Color.Blue;
                        break;

                    // GREEN: On Time / Actual
                    case "departed":
                    case "on time": // If the API explicitly reports "On Time"
                    case "actual": // Represents a successful departure/arrival time
                        statusColor = System.Drawing.Color.Green;
                        break;

                    // --- PRIORITY 3: Ambiguous/Unknown (GREY) ---

                    // GREY: No live estimate or unknown/default status
                    case "no live estimate":
                    case "status unknown":
                    case "n/a":
                    default:
                        statusColor = System.Drawing.Color.DarkGray;
                        break;
                }

                // Apply the determined color to the cell
                statusCell.Style.ForeColor = statusColor;
            }
        }

        private void ConfigureDeparturesGridView()
        {
            // Only configure if the grid is empty
            if (dvgDepartures.Columns.Count > 0) return;

            // Define column structure: HeaderText, DataPropertyName, Min/Preferred Width
            var columnDefinitions = new (string HeaderText, string DataPropertyName, int MinWidth)[]
            {
                ("Destination", "Destination", 200),
                ("Platform", "Platform", 90),
                ("Scheduled", "ScheduledTime", 100),
                ("Train", "TrainHeadcode", 80),
                ("Operator", "TrainOperator", 180),
                ("Status", "Status", 120),
                ("Expected", "EstimatedTime", 100)
            };

            // --- GLOBAL STYLE SETTINGS ---
            // 1. Cell Style (Used for all data rows)
            DataGridViewCellStyle defaultCellStyle = new DataGridViewCellStyle();
            defaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            defaultCellStyle.Font = new Font("Segoe UI", 9F);
            defaultCellStyle.ForeColor = System.Drawing.Color.White;
            // Ensure row striping works with the default style

            // 2. Header Style (Applied to the DataGridView's column headers)
            DataGridViewCellStyle headerStyle = new DataGridViewCellStyle();
            headerStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            headerStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            headerStyle.BackColor = System.Drawing.Color.FromArgb(50, 50, 60);
            headerStyle.ForeColor = System.Drawing.Color.Cyan;

            // --- Apply Global Styles to the DataGridView ---
            dvgDepartures.ColumnHeadersDefaultCellStyle = headerStyle;
            dvgDepartures.DefaultCellStyle = defaultCellStyle;

            // Note: Due to the environment issue, we skip explicit SelectionBackColor/ForeColor, 
            // relying on Windows/VS default highlighting, but the structural improvements are complete.

            // --- Column Creation Loop ---
            foreach (var def in columnDefinitions)
            {
                DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
                col.Name = def.HeaderText;
                col.HeaderText = def.HeaderText;
                col.DataPropertyName = def.DataPropertyName;

                // Apply the default cell style to this specific column
                col.DefaultCellStyle = defaultCellStyle;

                // Use Minimum Width, and let the grid handle resizing
                col.Width = def.MinWidth;
                // Attempt to fit content, allowing the grid to manage overflow
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;

                dvgDepartures.Columns.Add(col);
            }

            // Global Grid Resizing Improvement: Allows the entire grid to auto-size upon loading
            dvgDepartures.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }

        private async Task LoadDeparturesAsync()
        {
            // State managment (Loading start)
            btnSearchStations.Enabled = false;
            btnRefreshDepartures.Enabled = false;
            lblStatus.Text = "Contacting Trainiac...";
            txtResults.Text = string.Empty;

            DepartureResponse? response = null;
            List<DepartureItem>? sortedDepartures = null; // Declare variable here (outside the success block)

            try
            {
                // --- START: Safety Check ---
                if (cbStations.SelectedValue == null)
                {
                    txtResults.Text = "Error: Please select a station before refreshing departures.";
                    return; // Exit the method immediately if no station is selected
                }
                // --- END: Safety Check ---

                // 1. Call the service and receive the structured container object
                response = await _railwayDataService.GetDeparturesAsync(cbStations.SelectedValue.ToString(), 25);

                // 2. Process and display the structured data
                if (response != null && response.Departures != null && response.Departures.Count > 0)
                {
                    // --- FIX: Implement Chronological Sorting ---
                    // Sort the list using the ScheduledDateTime property, earliest first.
                    sortedDepartures = response.Departures
                        .OrderBy(d => d.ScheduledDateTime)
                        .ToList();

                    // DataGridView population code: THIS IS WHERE THE DATA APPEARS
                    dvgDepartures.DataSource = sortedDepartures; // Use the sorted list!
                    dvgDepartures.AutoGenerateColumns = false;
                    dvgDepartures.AllowUserToAddRows = false;

                    // Call the configuration method to ensure columns exist
                    ConfigureDeparturesGridView();

                    // --- START: Apply Row Striping for Readability ---
                    for (int i = 0; i < dvgDepartures.Rows.Count; i++)
                    {
                        if (i % 2 != 0)
                        {
                            dvgDepartures.Rows[i].DefaultCellStyle.BackColor = System.Drawing.Color.LightGray;
                        }
                    }

                    // Timestamp display
                    lblLastUpdated.Text = $"Data retrieved at: {response.GeneratedAt}";
                }
                else
                {
                    // No data found block
                    dvgDepartures.DataSource = null; // clear previous data
                    dvgDepartures.DataSource = new List<object> { "--- No departures found for this time slot ---" };
                    dvgDepartures.AutoGenerateColumns = true;
                    dvgDepartures.AllowUserToAddRows = false;
                    txtResults.Text = "No departures were returned for this station/time.";
                }
            }
            catch (HttpRequestException ex)
            {
                txtResults.Text = "NETWORK ERROR: Could not reach the API. Please check your internet connection.";
            }
            catch (Exception ex)
            {
                txtResults.Text = $"APPLICATION ERROR: {ex.Message}";
            }
            finally
            {
                // Remaining UI restoration logic
                txtStation.Enabled = true;
                btnSearchStations.Enabled = true;
                btnRefreshDepartures.Enabled = true;
                lblStatus.Text = string.Empty;
            }
        }


        // --- Departure Search (Handles structured data and loading state manually) ---
        private async void btnRefreshDepartures_Click(object? sender, EventArgs e)
        {
            await LoadDeparturesAsync();
        }

        // --- Helper Method for Station Search ---
        private async Task RunStationSearchAsync(Action<List<StationInfo>> resultsHandler)
        {
            // Declaration MUST be at the very top of the method
            string oldSearchText = btnSearchStations.Text;

            btnSearchStations.Enabled = false;
            btnRefreshDepartures.Enabled = false;
            btnSearchStations.Text = "Searching...";
            txtResults.Text = "Contacting Trainiac…";
            txtStation.Enabled = false;

            try
            {
                // FIX: Call the service and capture the actual list of stations
                List<StationInfo> stations = await _railwayDataService.SearchStationsAsync(txtStation.Text);

                // FIX: Pass the captured list to the handler (the lambda function)
                resultsHandler(stations);
            }
            catch (Exception ex)
            {
                // Handle search errors
                txtResults.Text = $"Unexpected search error:\r\n{ex.Message}";
            }
            finally
            {
                // Restore UI state, using the variable declared at the start
                txtStation.Enabled = true;
                btnSearchStations.Text = oldSearchText;
                btnSearchStations.Enabled = true;
                btnRefreshDepartures.Enabled = true;
            }
        }

        private async void cbStations_SelectedIndexChanged(object? sender, EventArgs e)
        {
            // Check if a station object was actually selected
            if (cbStations.SelectedItem is StationInfo selectedStation)
            {
                // 1. Update the visual display of the current station
                lblCurrentStationInfo.Text = $"Current Station: {selectedStation.Name} (CRS: {selectedStation.Crs})";
            }
            else
            {
                // 2. clear the visual display if nothing is selected
                lblCurrentStationInfo.Text = "Current Station: Not Selected";
            }

            await LoadDeparturesAsync();
        }

    }
}
