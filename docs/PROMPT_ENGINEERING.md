# Gemini prompt and output

Application’s `AnalystPrompt` serializes the weather snapshot into one prompt. It requests three prose fields, a complete outfit, item-specific reasons, practical clothing tips and activities suited to the conditions. Feels-like temperature and European AQI are optional inputs. [API contract](API_GUIDELINES.md) The controller passes client-provided values. It does not fetch a verified forecast or invoke the Application weather context builder.

The typed HttpClient calls Gemini `generateContent` using the configured model. Generation settings are temperature 0.7, maximum output of 8,192 tokens and JSON response MIME type. The adapter joins the first candidate's text parts, trims optional Markdown fences and deserializes case-insensitively to the response DTO. It requires nonblank summary, clothing and activity fields. Empty output, parse exceptions and provider errors follow the [AI error path](ERROR_HANDLING.md).

Application prompt interfaces and the weather context builder exist as extension points. Adding input bounds and broader evaluation fixtures and assessing prompt injection and weather advice are proposed improvements. Treat generated text as advisory. Keep keys and private data out of prompts, documentation and tests.

## Reviewing a prompt change

Start with a synthetic rainy-day snapshot. Include the location, condition, humidity and UV index, then compare temperature and wind with explicit units against legacy callers that omit units. Inspect all three result fields. The prompt includes a JSON-encoded snapshot and asks for raw JSON. Malformed optional sections can fall back independently while the three prose fields remain required. The generation temperature controls variation in wording and does not establish factual accuracy.

For a proposed parser or builder change, exercise an empty candidate, fenced JSON, malformed JSON and a valid object missing one field. Record whether each case yields a failure Result or a successful DTO with incomplete content. Check what the Web cards would display. Treat location text as untrusted input. Dedicated system instructions, few-shot examples, personas and multilingual output are earlier design proposals that would need evaluation fixtures before adoption.
