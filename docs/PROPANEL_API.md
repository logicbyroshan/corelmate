# ProPanel Client ID-Card Fields API Contract

When the designer enters a **Client / Order ID** and clicks **`Fetch`** in **Step 1** of the CorelMate **`IDCard`** Docker, CorelMate fetches the client's expected ID Card fields so the designer can check/uncheck which fields appear on the active card design before analysis and cross-checking.

## Request Details

- **Method**: `GET`
- **Default URL Template**: `http://localhost:5000/api/propanel/clients/{id}/fields` (configurable in `Advanced` -> `ProPanel Client Fields API` and persisted locally in `%LOCALAPPDATA%\CorelMate\propanel_config.txt`; API keys are encrypted per-user with Windows DPAPI and require `https://` for non-loopback hosts)
- **Headers**:
  - `Accept: application/json`
  - `Authorization: Bearer <apiKey>` (when an optional Key is configured)
- **URL Substitution**:
  - `{id}` or `{clientId}` in the configured template is replaced with URL-encoded Client ID.
  - If no placeholder is present, `/{clientId}` is appended to the URL path.

## Supported Response Shapes (JSON)

CorelMate accepts any of the following JSON response payloads (`HTTP 2xx`):

### 1. Client Object + String Array (Recommended)
```json
{
  "clientName": "Manan Child Care",
  "fields": [
    "Photo",
    "Student Name",
    "Class & Section",
    "Father Name",
    "Phone No",
    "DOB"
  ]
}
```

### 2. Client Object + Detailed Field Objects
```json
{
  "clientName": "St. Xavier School",
  "fields": [
    { "name": "Photo", "required": true },
    { "name": "Student Name", "tag": "@Name", "required": true },
    { "name": "Father Name", "tag": "@FatherHusbandName", "checked": true },
    { "name": "Blood Group", "checked": false }
  ]
}
```

### 3. Plain JSON Array
```json
["Photo", "Name", "Class", "Phone", "Address"]
```

## Target-Guided Analysis & Strict Cross-Check

- After checking/unchecking fields in Step 1 and clicking **`Next → Find Checked Fields`**:
  - CorelMate scans the active CorelDRAW page for **only** the checked ProPanel fields (demoting unrequested auto-guesses back to static).
  - Each checked field displays a live **`✓ @Tag`** or **`⚠ @Tag`** cross-check badge.
  - **`Generate Template`** stays locked until every checked field is matched on the card (via auto-detection, AI Decide, `+ Add Field`, or unchecking unused fields in Step 1).
