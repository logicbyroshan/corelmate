# Decision AI (`/v1/systemone`) Integration for ID Card Analysis

CorelMate supports any **`/v1/systemone`**-compatible Decision Model server (`Kev`, `H2O-Lightning-4B`, `Jev`, `Mammoth-1`, `Laya`, or `pplx-decider`) to make ID Card classification predictable even on complex layouts or real sample cards (for example, when a card shows real names like `"Rohan Verma"` instead of `"XXXXXX"`).

## Recommended Model Fit

| Model | License | Practical Hardware Fit |
| --- | --- | --- |
| **`kev-0.8b`** *(Default)* | Apache 2.0 | Best fit for CPU / 16 GB RAM PCs (without discrete GPU) or small 4 GB GPUs. Exposes `/v1/systemone` natively. |
| **`h2o-lightning-4b`** | Apache 2.0 | Strong accuracy with quantized GGUF (`Q4`) or lightweight GPU (`>= 6 GB VRAM`) behind a `/v1/systemone` shim. |
| **`kev-4b` / `mammoth-1` / `pplx-decider-v1.2`** | Apache 2.0 / MIT | Recommended when running on a dedicated GPU workstation (`16-48 GB VRAM`) or remote API server. |
| **`jev-latest`** | Hosted Proprietary | Zero local hardware needed; configure hosted `/v1/systemone` URL + API key in CorelMate. |

## How CorelMate Uses `/v1/systemone`

1. First, CorelMate runs its offline coordinate + typography analyzer (`IdCardTemplateAnalyzer`).
2. Clicking **`AI Decide`** in the **`IDCard`** Docker sends a single `POST` request (`model`, `state` with mm dimensions/shapes/text coordinates, and typed `noul`/`choice` questions) to the configured URL (`http://localhost:8000/v1/systemone` by default).
3. Calibrated probability answers (`>= 0.55` confidence) refine:
   - `is_id_card`
   - `photo_frame_id`
   - Per-shape role (`dynamic_value` vs `static_label` vs `static_header_or_footer`)
   - Per-field placeholder key (`name`, `designation`, `dob`, `doj`, `father_husband_name`, `blood_group`, `mobile`, `address`, etc.)
4. If the endpoint is offline or unconfigured, CorelMate cleanly keeps all offline deterministic rules without blocking export.
