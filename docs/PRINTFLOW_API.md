# PrintFlow Template Import & Auto-Print API Contract

When the user clicks **`Send to PrintFlow`** inside the CorelMate **`IDCard`** Docker, CorelMate automatically exports the Clean/Tagged Template PDF + PrintFlow v2.0 JSON non-destructively from the active CorelDRAW page and posts them directly to PrintFlow in the background so PrintFlow can pull panel data, apply mappings, generate single-card-per-page PDFs, and print/export automatically.

## Request Endpoint

- **Method**: `POST`
- **Default URL**: `http://localhost:5000/api/printflow/templates/import` (configurable in the `IDCard` Docker and stored locally in `%LOCALAPPDATA%\CorelMate\printflow_config.txt`; API keys are encrypted per-user with Windows DPAPI)
- **Content-Type**: `multipart/form-data`
- **Headers**:
  - `Authorization: Bearer <apiKey>` *(optional; when configured in `Advanced -> PrintFlow API -> Key`. Sending an API key to a non-loopback host requires `https://`)*
  - `X-CorelMate-Client: 1.18.1`
  - `X-PrintFlow-AutoPrint: 1` (when **Auto-start print job on PrintFlow** is checked, otherwise `0`)

## Multipart Form Fields

| Field Name | Content-Type | Description |
| --- | --- | --- |
| `metadata` | `application/json` | PrintFlow API envelope containing `apiVersion`, `autoStartPrint`, `documentName`, and full `template` (`schemaVersion: "2.0"`). |
| `documentName` | `text/plain` | Base document name. |
| `autoStartPrint` | `text/plain` | `"true"` or `"false"`. |
| `templatePdf` | `application/pdf` | Clean Empty or Mapping-Tagged editable PDF (`*_Template.pdf`). |

## Example `metadata` Payload

```json
{
  "apiVersion": "1.0",
  "autoStartPrint": true,
  "documentName": "Jainam_Staff_Card",
  "template": {
    "schemaVersion": "2.0",
    "generator": "CorelMate",
    "document": "Jainam_Staff_Card",
    "pageIndex": 1,
    "isIdCardDetected": true,
    "detectionConfidence": 95,
    "card": {
      "widthMm": 54.00,
      "heightMm": 86.00,
      "orientation": "portrait",
      "unit": "mm",
      "origin": "top-left"
    },
    "photoSlot": {
      "found": true,
      "shapeId": 2,
      "shapeType": "rectangle",
      "xMm": 17.00,
      "yMm": 23.00,
      "widthMm": 20.00,
      "heightMm": 24.00,
      "hasSampleImageStripped": true
    },
    "dynamicFields": [
      {
        "id": "field_1",
        "key": "name",
        "placeholder": "@Name",
        "label": "Name",
        "xMm": 6.00,
        "yMm": 49.00,
        "widthMm": 42.00,
        "heightMm": 4.00,
        "alignment": "center",
        "font": "Arial",
        "sizePt": 11.0,
        "color": "#CC0000"
      }
    ]
  }
}
```

## Expected Server Response

- Return any HTTP `2xx` status code (e.g. `200 OK` or `202 Accepted`) to confirm receipt and trigger/queue batch printing on PrintFlow.
