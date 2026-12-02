# API reference

Local base URL `https://localhost:7008/api/v1`. Controllers use fixed route prefixes. There is no authentication requirement, pagination protocol, or public rate-limit policy in the application. The separate `GET /health` endpoint checks host health and has no provider probes.

| Method and route | Query or body | Success data |
| --- | --- | --- |
| GET `/Weather/current` | `latitude`, `longitude`, optional `units`, `timezone`, `language` | Coordinates, conditions, temperatures, wind, humidity, pressure, visibility, day flag, AQI, UV and precipitation chance |
| GET `/Weather/hourly` | Same weather parameters, plus `hours` (default 24) | Coordinates, units, timezone, `hours[]` with time, temperature, wind speed, precipitation chance and condition |
| GET `/Weather/forecast` | Same weather parameters | Coordinates, units, timezone, `days[]` with date, temperature extremes, max wind, precipitation chance and condition. Provider default determines daily count |
| GET `/Weather/astronomy` | `latitude`, `longitude`, optional `date` (default UTC current date/time) | Date, coordinates, sunrise, sunset, solar noon, daylight and sunshine durations, lunar phase, illumination and nullable rise/set times |
| GET `/Location/search` | `query`, `count` (default 10), `language` (default en) | List of locations, possibly empty |
| GET `/Location/reverse` | `latitude`, `longitude`, `language` (default en) | Location with a coordinate fallback if lookup fails. Reverse results use GMT as a placeholder timezone |
| POST `/AiSummary` | Six strings shown below, optional `feelsLike` (temperature with unit) and `aqi` (European AQI number) | Plain `summary`, `clothing`, `activity` strings and optional `details` |

Send latitude from -90 to 90 and longitude from -180 to 180. The weather DTOs default to `Metric` (°C, km/h), with `Imperial` (°F, mph) available. Visibility remains in metres. Current UV and precipitation chance map from daily maximum values, and AQI is European. Weather requests fall back to provider timezone `auto`. The weather DTOs accept `language`, but the services do not use it to localize descriptions. Conditions have `code`, `description` and `providerCode`. Location fields include `id`, `name`, `latitude`, `longitude`, `country`, `region` and `timezone`.

```sh
curl "https://localhost:7008/api/v1/Weather/current?latitude=28.61&longitude=77.21&units=Metric"
```

GET response shape is `{"data": ..., "success": true, "errors": [], "meta": null}`. AI request example:

```json
{
  "location": "New Delhi",
  "temperature": "25 °C",
  "condition": "Clear sky",
  "humidity": "50%",
  "wind": "12 km/h",
  "uvIndex": "4"
}
```

AI provider failures return HTTP 400 with `{"error":{"message":"...","code":null,"details":[]}}`. Model-binding and handled exception errors use the GET-style envelope with `success: false`. See [error handling](ERROR_HANDLING.md).

Registered FluentValidation rules run before controller actions. Hourly requests accept 1 to 48 hours (default 24). Search accepts count 1 to 100 and at least two characters. Errors return a 400 envelope. Astronomy also uses DataAnnotations. A missing numeric property may bind to zero.

## Try the two response formats

For a one-hour forecast, request `GET /api/v1/Weather/hourly?latitude=28.61&longitude=77.21&hours=1&units=Metric`. Read `data.timezone` and `data.units` alongside `data.hours[0]`. Each hour includes time, temperature, windSpeed, precipitationChance and condition. An empty location search is a successful list response and should be handled independently of HTTP failures.

Submit the six-field JSON example above to `POST /api/v1/AiSummary` using the Development Swagger UI. A synthetic example of its success body is:

```json
{"summary":"Rain is likely.","clothing":"Bring a raincoat.","activity":"Choose an indoor activity."}
```

`details.outfit` contains `{category, name, reason}` entries. The API returns a structured outfit only with upper and lower coverage (or a full-body garment) and footwear. `details.clothingTips` contains up to two strings. `details.activities` contains `{name, reason, setting, timing?, indoorAlternative?}` entries. Sections can be empty independently. Clients can always read the original prose.

The route prefix fixes the public version at v1. A change to wrapping, units, field names or enforcement of previously inactive validation needs a compatibility review with the browser client. Search count and forecast hours limit individual results. There is no cursor or next-page contract.
