# Niro Studio — Implementation and UI Test Notes

## Purpose

Niro Studio is a single-page React + TypeScript interface for a configured AI
HTTP API. It provides one workspace with five modes:

- Create images and video
- Chat with a selected model
- Run an agent turn with tool/session support
- Generate embeddings
- Classify text using configurable questions

The app uses the near-black and purple visual direction from the original
product brief. It has no authentication screen, local account system, or
database-backed UI.

## What has been implemented

### Application shell

- Responsive Niro wordmark and mode navigation.
- Modes:
  - `Create`
  - `Chat`
  - `Agent`
  - `Embeddings`
  - `Classify`
- Loading state while provider availability is requested.
- API-unavailable state with a retry button.
- Near-black background, purple accent, rounded composer, chip controls, and
  responsive horizontal navigation.
- Keyboard behavior:
  - Enter submits.
  - Shift+Enter inserts a newline.
  - Escape closes open popovers.
- Stable `data-testid` attributes are included on interactive and meaningful
  result elements to support UI testing.

### API client

The typed client lives in `artifacts/niro-studio/src/api/client.ts`.

- Base URL:
  - `VITE_API_BASE` when configured
  - `http://localhost:5000` by default
- JSON request/response handling with camelCase fields.
- HTTP errors include the status code and response body.
- `AbortController` support for cancellable requests.
- SSE parsing for `/api/ai/chat/stream`.
- API routes used by the client:
  - `GET /api/ai/providers`
  - `POST /api/ai/chat`
  - `POST /api/ai/chat/stream`
  - `POST /api/ai/chat/json`
  - `POST /api/ai/agent`
  - `POST /api/ai/embeddings`
  - `POST /api/ai/generate`
  - `GET /api/ai/generate/{provider}/{providerJobId}`
  - `POST /api/ai/classifications`

### Provider catalog

The static capability catalog lives in
`artifacts/niro-studio/src/catalog/providers.ts`.

It contains model defaults and UI limits for:

- Dummy
- OpenAI
- Gemini
- Anthropic
- DeepSeek

The runtime provider response controls which providers are shown. The catalog
controls which operations and controls are available for each provider.
Anthropic and DeepSeek are excluded from Embeddings because they do not expose
an embedding API in the specified contract.

### Create mode

- Image and video prompt composer.
- Provider row populated from `generationProviders`.
- Operation selection:
  - Text to image
  - Edit image
  - Image to image
  - Text to video
  - Image to video
- Provider-specific model, aspect ratio, quality, count, and duration controls.
- Reference image and mask attachments converted to base64 in the browser.
- OpenAI mask support.
- Gemini Enterprise toggle for `WhiteIsEdit` masks.
- Negative prompt control.
- Image results rendered from base64 or URI.
- Video jobs show queued/processing state and poll every five seconds.
- Retry button is shown when `errorRetryable` is true.
- `content_blocked` receives the dedicated blocked-prompt message.
- Generated results are shown in a gallery and pin the composer lower in the
  page.

### Chat mode

- Provider, model, temperature, max output tokens, and system instruction
  controls.
- Streaming assistant responses from SSE deltas.
- Fallback to `/api/ai/chat` if the stream request fails.
- Conversation history is sent on subsequent requests.
- JSON toggle uses `/api/ai/chat/json`.
- JSON responses render as category, confidence, and summary cards.
- Token/model metadata is shown below completed assistant messages.

### Agent mode

- Shares the thread presentation used by Chat mode.
- Tools on/off control.
- Maximum iteration control.
- Sends and stores `sessionId` for continued turns.
- New session action clears the current session and thread.
- Tool calls are displayed as chips.
- Maximum-iteration stops are called out in the assistant result.
- Empty state explains the Dummy provider's Echo/GetTime behavior.

### Embeddings mode

- Provider row restricted to Dummy, OpenAI, and Gemini.
- One text per line becomes one embedding input.
- Single-line input is sent through `prompt`; multiple lines are sent through
  `texts`.
- Optional dimensions control.
- Gemini task types:
  - `RETRIEVAL_QUERY`
  - `RETRIEVAL_DOCUMENT`
  - `SEMANTIC_SIMILARITY`
- One result card per vector.
- Each card shows the source text, dimensions, and first eight values.
- Vector JSON copy button.

### Classify mode

- Composer text is sent as the classification `state`.
- Question builder supports:
  - Noul
  - Choice
  - Score
- Noul supports optional yes/no labels.
- Choice supports one label per line.
- Score requires two to ten ordered levels.
- Client-side validation checks:
  - Non-empty state
  - At least one question
  - Non-empty unique question IDs
  - At least one non-empty choice label
  - Two to ten non-empty score levels
- Noul results render a probability bar.
- Choice results render the selected label and probability bars.
- Score results render the score, nearest legend entry, and probability bars.
- Model and request ID are displayed with the result.
- Classification errors include the message about
  `AI:Jev:ApiKey` when a request has an HTTP status.

## Main source files

```text
artifacts/niro-studio/
├── src/
│   ├── api/client.ts                  # Typed API and SSE client
│   ├── catalog/providers.ts           # Provider capability catalog
│   ├── components/
│   │   ├── AspectRatioMenu.tsx
│   │   ├── Chip.tsx
│   │   ├── Composer.tsx
│   │   ├── modes.tsx                  # Create, Chat, Agent, Embeddings, Classify
│   │   ├── Popover.tsx
│   │   └── ProviderRow.tsx
│   ├── App.tsx                        # Shell and provider bootstrap
│   └── index.css                      # Theme and responsive styling
└── package.json
```

## Manual UI test checklist

These checks assume a compatible API is available at `VITE_API_BASE` and
returns the response shapes from the original API brief.

### Bootstrap and navigation

- [ ] Open the app and confirm the loading state appears briefly.
- [ ] Confirm the provider request is made once on initial load.
- [ ] Confirm all five mode buttons are visible when the API responds.
- [ ] Switch between modes and confirm the active button changes.
- [ ] Refresh the page and confirm the app starts in Create mode.
- [ ] Stop or point the API to an invalid URL and confirm the API-unavailable
      state and `Try again` button appear.
- [ ] Click `Try again` and confirm the provider request is retried.
- [ ] At a narrow viewport, confirm mode navigation scrolls horizontally.

### Create mode

- [ ] Confirm the Create hero title is `Create the Perfect Image`.
- [ ] Click each suggestion pill and confirm it fills the composer.
- [ ] Select a provider and confirm its model, ratios, quality, count, and
      operation controls update.
- [ ] Open the operation popover and select another allowed operation.
- [ ] Open the aspect-ratio popover and confirm each row has a selectable
      state and the selected row has a check.
- [ ] Press Escape with a popover open and confirm it closes.
- [ ] Increase and decrease count and confirm the provider maximum is enforced.
- [ ] Enter a negative prompt through the More popover.
- [ ] Submit a text-to-image request and confirm the image renders in the
      gallery from base64 or URI.
- [ ] Attach a reference image and confirm the request uses ImageEdit when
      allowed, otherwise ImageToImage.
- [ ] Attach a mask where supported and confirm the mask format is sent.
- [ ] Select a video operation and confirm the title changes to
      `Create the Perfect Video`.
- [ ] Submit a processing video request and confirm polling occurs every five
      seconds until Succeeded or Failed.
- [ ] Return a retryable failure and confirm the Retry action appears.
- [ ] Return `content_blocked` and confirm the dedicated blocked-prompt copy.

### Chat mode

- [ ] Confirm only providers returned in `chatProviders` are listed.
- [ ] Change provider and confirm the default model changes.
- [ ] Edit model, temperature, max output tokens, and system instructions.
- [ ] Submit a normal prompt and confirm assistant deltas append in order.
- [ ] Confirm the completed response shows model, token count, and finish
      reason.
- [ ] Send a second prompt and confirm prior User/Assistant messages are sent
      as history.
- [ ] Force an SSE failure and confirm the client falls back to `/api/ai/chat`.
- [ ] Toggle JSON and confirm the structured result card renders.
- [ ] Abort an in-flight request and confirm no stale assistant result is
      appended.

### Agent mode

- [ ] Confirm the empty state mentions Echo and GetTime.
- [ ] Toggle tools off and on.
- [ ] Change maximum iterations.
- [ ] Submit a Dummy prompt containing `Echo` or `GetTime`.
- [ ] Confirm tool calls render as chips.
- [ ] Submit another prompt and confirm the previous `sessionId` is sent.
- [ ] Confirm `New session` clears the thread and session.
- [ ] Return `maxIterationsReached: true` and confirm the stopped message.

### Embeddings mode

- [ ] Confirm Anthropic and DeepSeek are not available.
- [ ] Submit one line and confirm it is sent as `prompt`.
- [ ] Submit multiple lines and confirm they are sent as `texts`.
- [ ] Enter dimensions and confirm the value is included.
- [ ] Select Gemini and confirm the task type control appears.
- [ ] Confirm each returned vector has a source card and copy control.
- [ ] Click copy and confirm the vector JSON is written to the clipboard.

### Classify mode

- [ ] Confirm the empty question builder state.
- [ ] Add one Noul, Choice, and Score question.
- [ ] Edit question IDs and instructions.
- [ ] Add optional Noul yes/no labels.
- [ ] Add choice labels on separate lines.
- [ ] Add two to ten ordered score levels.
- [ ] Try submitting duplicate IDs and confirm validation blocks the request.
- [ ] Try submitting a Choice with no labels and confirm validation blocks it.
- [ ] Try submitting a Score with fewer than two levels and confirm validation
      blocks it.
- [ ] Submit valid state and questions and confirm the request body matches
      the classification contract.
- [ ] Confirm Noul, Choice, and Score results render differently.
- [ ] Confirm model and request ID appear above the classification results.
- [ ] Return an HTTP error and confirm the error mentions
      `AI:Jev:ApiKey`.

### Shared behavior and accessibility

- [ ] Confirm empty prompts disable submit.
- [ ] Confirm Shift+Enter inserts a newline instead of submitting.
- [ ] Confirm submit shows a loading/spinner state.
- [ ] Confirm error messages retain the composer text where applicable.
- [ ] Confirm generated image alt text uses the prompt.
- [ ] Confirm buttons and inputs have stable `data-testid` values.
- [ ] Confirm the layout remains usable below 720px wide.

## Verification already completed

- `pnpm --filter @workspace/niro-studio run typecheck` passes.
- `PORT=4173 BASE_PATH=/ pnpm --filter @workspace/niro-studio run build`
  passes.
- The managed Niro Studio web workflow starts successfully.

## Current limitation

The frontend depends on the AI API contract described above. If the API server
does not expose `/api/ai/providers`, the app intentionally stops at the
“Niro is waiting for the API” state instead of showing fake providers or fake
results. Configure `VITE_API_BASE` to a reachable compatible API before testing
the operation flows.

## App memory for future work

- Keep the five modes in the shared Niro shell; do not turn them into separate
  products or add an auth wall unless the product requirements change.
- Provider availability must come from `/api/ai/providers`; the local catalog
  is only for UI labels, defaults, and capability limits.
- Do not invent new AI routes. Add any future route only when the backend
  contract is updated alongside the client.
- Preserve the typed client and camelCase request/response shapes.
- Preserve the near-black/purple visual language, rounded composer, chips, and
  responsive behavior.
- Keep provider choice persisted per mode with the existing local-storage
  convention.
- Keep errors explicit and visible; never replace API failures with mock data.
- Any future generated media flow must preserve AbortController cancellation,
  provider-job polling, retryability, and content-blocked messaging.
- Any future classification change must keep unique question IDs and the
  question-type-specific validation/results.