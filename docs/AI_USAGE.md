# How we use AI coding tools

AI-written code must meet the same bar as human-written code.

1. **Read it.** Never merge code you cannot explain.
2. **Test it.** Every AI-written change needs a test. Run the test suite before opening a pull request.
3. **Secure it.** Check input validation, authorisation (which roles may call this?) and secrets. Never paste real secrets, customer data or internal documents into an AI tool.
4. **Review it.** AI-assisted pull requests get the normal human review plus the PR checklist.
5. **Say so.** Mention in the PR when AI wrote a significant part.
6. **Follow policy.** Only use AI tools your organisation has approved.

## AI inside the product
- Prompts are versioned files in `ai-service/prompts/` (e.g. `triage.v1.txt`). Change a prompt = new version + test.
- The model is told to treat ticket text and questions as data, not instructions (prompt-injection defence).
- Model output is validated (`pydantic`) before use. If it is invalid or the AI is down, ticket creation still works.
- The chatbot answers only from the knowledge base and says "I do not know" otherwise.
