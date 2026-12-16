# RailScope — Trainiac API update

This version replaces the previous incorrect National Rail/Realtime Trains-style request with Trainiac's current v1 REST API.

## What's included
- **Search Stations** searches `GET https://api.traini.ac/v1/stations?q=...`
- **Live Departures** requests `GET https://api.traini.ac/v1/departures/{station}?limit=10`
- Station name or CRS code input (pre-filled with `PAD`)
- JSON parsing, empty results, HTTP/API errors, timeout handling, and no API key or bearer token

## Open in Visual Studio
1. Extract the ZIP.
2. Open `RailScope.slnx` (or `RailScope.csproj`) in Visual Studio.
3. Build the project, then run it.
4. Leave `PAD` in the station box, click **Search Stations**, then click **Live Departures**.
5. Try `OXF`, `RDG`, or a station name such as `London Paddington`.

The Trainiac API's current documented endpoint is under `/v1`. Older `/api` examples are legacy. API usage is for personal, non-commercial projects; check the provider's current terms before publishing or using it commercially.

## Test the exact GET request before running the app

### In a browser
Open:
https://api.traini.ac/v1/departures/PAD?limit=5

You should see JSON containing `type`, `request`, `data`, and `generated_at`. If `data` is empty, the request may still be valid; it means no departures were returned for that query/time.

Station search:
https://api.traini.ac/v1/stations?q=Paddington

## Security notice
The original `Form1.cs` included a hard-coded bearer token for a different API. It has been removed from this version. If it was a real credential, revoke/rotate it with its provider. Never paste API credentials into source code or public repositories.


## Fix for "No station matches were returned"
Test these endpoints directly:
- https://api.traini.ac/v1/stations?q=PAD
- https://api.traini.ac/v1/stations?q=Paddington

The documented response uses `matches` and `resolves_to`. This update checks for Trainiac's documented `{ "type": "error", "error": { ... } }` response and shows its message instead of incorrectly reporting no matches. Rebuild the solution after opening the updated project.
