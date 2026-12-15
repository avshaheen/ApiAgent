# API Agent

[![build](https://github.com/avshaheen/ApiAgent/actions/workflows/ci.yml/badge.svg)](https://github.com/avshaheen/ApiAgent/actions/workflows/ci.yml)

An AI agent that **calls external APIs by itself**. You ask in plain English. The AI decides which tools it needs, the app calls the real APIs, and the AI answers using the results. Every step is shown under the answer.

Same stack and same 3-project layout as your other projects. It needs **no pgvector and no embeddings**: this project is about **tool calling** (also called function calling).

| Tool (what the AI sees) | External API (free, no key) |
| --- | --- |
| `get_current_weather(city)` | Open-Meteo geocoding + forecast |
| `get_weather_forecast(city, days)` | Open-Meteo |
| `convert_currency(amount, fromCurrency, toCurrency)` | ExchangeRate-API open access (rates once a day) |
| `get_country_info(country)` | REST Countries |
| `get_public_holidays(countryCode, year)` | Nager.Date |
| `get_current_date_time(timeZone)` | none (built into .NET) |

## How one question is answered

```
"I'm going to Japan. How much is 500 AED in their currency?"

AgentService sends: rules + chat history + question + the 6 tool descriptions
   AI  -> "call get_country_info(country: Japan)"           (no text yet, just a request)
   C#  -> CountryTool calls restcountries.com -> { currencies: ["JPY (Japanese yen, ¥)"], ... }
   AI  -> "call convert_currency(500, AED, JPY)"
   C#  -> CurrencyTool calls open.er-api.com   -> { rate: 41.2, convertedAmount: 20600 }
   AI  -> "500 AED is about 20,600 Japanese yen (according to ExchangeRate-API)."   <- final text
```

The loop (AI asks for a tool, C# runs it, the result goes back to the AI, repeat) is done by `FunctionInvokingChatClient` from Microsoft.Extensions.AI. Look for `.UseFunctionInvocation()` in `AgentService`. `Agent:MaxToolRounds` stops it from looping forever.

The **AI never touches the internet**. It only asks for a function by name with arguments. Your C# code decides what really runs, which is why tools are safe to control.

## Run it

1. **Model:** `llama3.2` (already installed) supports tool calling. Bigger models choose tools more reliably. To try one, run `ollama pull qwen2.5:7b` and set `"ChatModel": "qwen2.5:7b"` in `appsettings.json`.
2. Open `backend/ApiAgent.slnx` in Visual Studio and build it.
3. Copy `ApiAgent.Application/appsettings.Development.example.json` to `appsettings.Development.json` in the same folder and put in your PostgreSQL password. (That file is git-ignored, so your password never ends up on GitHub.)
4. Package Manager Console:
   ```
   Add-Migration InitialCreate -Project ApiAgent.DataAccess -StartupProject ApiAgent.Application
   ```
5. Press **F5**. `http://localhost:5110/api/health` should show `OK` for both.
6. Start the frontend:
   ```
   cd frontend
   npm install
   npm start
   ```
   Then open http://localhost:4200.
7. Click the example questions. Open **"Used N tools"** under an answer to see the arguments the AI chose and what each API returned. The **Tools** page shows the tools exactly as the AI receives them.

Ports: 5080 Chat with PDF, 5090 Support Assistant, 5100 Product Search, 5110 API Agent.

## Project map

```
backend/
  ApiAgent.Domain/        Conversation, Message (+ ToolCall saved as JSON), MessageRole
  ApiAgent.DataAccess/    AppDbContext, EntityConfigurations, Migrations
  ApiAgent.Application/
    Tools/                IAgentTool                     <- the contract every tool implements
                          WeatherTool, CurrencyTool, CountryTool, HolidayTool, DateTimeTool
                          ExternalApiClient              <- the one place that does HTTP; turns failures into ToolException
                          ToolException                  <- message goes back to the AI ("City not found")
    Services/             AgentService (the agent loop), ToolService (collects all tools), ConversationService
    Controllers/          ConversationsController, ToolsController, HealthController
    Configurations/       OllamaConfigs, AgentConfigs, ExternalApisConfigs (all API URLs)
    ApiAgent.Application.http

frontend/src/app/
  features/chat/          chat-page + tool-steps (the "Used tools" panel)
  features/tools/         tools-page
```

## Add your own tool (about 10 minutes)

1. Copy `DateTimeTool.cs` (the simplest one) to `Tools/JokeTool.cs`.
2. Write a method with `[Description]` on it and on each parameter. Call your API through `IExternalApiClient`.
3. Return a small `record`. It is turned into JSON for the AI.
4. Register it with `services.AddScoped<IAgentTool, JokeTool>();` in `AddTools`.
5. Run the app. It appears on the Tools page and the AI can use it. Nothing else changes, which is the Open/Closed principle.

## Good to know

- **Descriptions matter most.** The AI only knows what the name, description and parameter descriptions say. If it calls the wrong tool, improve the descriptions first.
- **Small models make mistakes.** `llama3.2` (3B) sometimes skips a tool or passes a wrong argument. The "Used tools" panel shows exactly what happened.
- **Errors are information.** When an API fails, the tool throws `ToolException`. Because `IncludeDetailedErrors = true`, the AI reads the message and can retry or explain it.
- **Attribution.** ExchangeRate-API's open endpoint asks for credit if you publish an app that uses it.
