RailScope

A desktop application for searching UK railway stations and viewing live train departures

RailScope uses the Trainiac API to retrieve station information and live departure data in a simple Windows Forms interface

If a Linux version is requested, then a rebuild will have to take place, as the app runs but doesn't function on Linux (Tested on Arch Linux)

Download:

Download the latest RailScope release at: https://github.com/Tk12305/RailScope/releases/latest

1. Download the Windows x64 ZIP file from the latest release
2. Extract the ZIP file to a folder
3. Open the extracted folder
4. Run the RailScope.exe

RailScope is published as a self-contained Windows application, so you do not need to install .NET separately

Requirements:

- Windows 10 or Windows 11 64-bit (ONLY 64-BIT COMPATIBLE) - no current Linux support
- Internet connection - Used to access the API

Features:

- Station Search: Search for railway stations using their name or CRS code
- Station Selection: Choose from matching stations using the dropdown list
- Live Departures: Retrieve live departure information for the selected station
- Departure Information: View train services and their associated service information
- Service Status: View colour-coded service statuses
- Refresh: Retrieve updated departure information

How to use RailScope:

1. Launch the RailScope.exe
2. Enter a station name or CRS code into the station search box
3. Click Search Stations
4. Wait for the matching stations to appear in the dropdown box
5. Select your desired station from the dropdown box. This is an essential step for RailScope to load the correct departures
6. The application will automatically retrieve departures for your selected station
7. Click Live Departures to refresh the departure information when needed

Important: Searching for a station alone does not select it. You must choose the correct station from the dropdown box before viewing its departures

Example stations:

You can try searching for these stations:

Station| CRS Code
London Paddington| PAD
Oxford| OXF
Reading| RDG

You can search using the Station Name or CRS code

Development:

RailScope is developed using:

- C#
- .NET 10
- Windows Forms
- Trainiac REST API
- JSON data processing

API:

RailScope uses the Trainiac API to retrieve railway information

An internet connection is required for station searches and live departure information

For Trainiac API information, visit https://api.traini.ac/

Please check the API provider's current terms of use before commercial use

The API is the one I registered for, so use it responsibly

Latest Release:

Download the latest compiled version from the Releases Page on the Repo https://github.com/Tk12305/RailScope/releases

---

RailScope
A railway departure information application
