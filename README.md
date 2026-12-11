# IP2GeoLocation

IP2GeoLocation connects to a configured SSH server and retrieves IP addresses associated with a selected activity. Select an address to look up its location details and view it on a map.

## Using the app

1. Open **Config** and enter the SSH server, port, username, and password.
2. Connect to the server.
3. Choose an activity and select **Get IPs**.
4. Select an IP address to see its location details and map position.

You can right-click an address to copy it or ping it. Location details are looked up using ipinfo.io, and the map uses GMap.NET.

SSH settings are stored in `IP2GeoLocation.config` beside the executable. The password is encrypted for the current Windows user.