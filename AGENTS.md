# RDSO Load Stable Project Instructions

## Project Scope and Safety

- This is the RDSO Load Stable Unity project targeting Meta Quest 3.
- Preserve existing project functionality. Inspect and understand existing systems before changing them.
- Obtain approval before changing architecture, packages, build settings, or other high-impact configurations.
- Railway procedures, acceptance criteria, and tolerances must come from approved RDSO documentation. Never invent them.

## Frozen Chain Prototype

- The existing chain prototype is frozen. Do not modify its geometry, joints, colliders, physics, scripts, or generator unless explicitly requested.
- Do not delegate chain prototype tasks to Ollama without explicit authorization.

## Validation Claims

- Distinguish **Editor Verified**, **Build Verified**, and **Device Verified** results.
- Never claim Quest 3 validation based only on Editor testing or a successful build. Device verification requires testing on actual Quest 3 hardware.

## AI Delegation Workflow

- Codex is the primary orchestrator and sole authority for project modifications. Delegate only useful, isolated tasks such as focused analysis, independent review, implementation proposals, lightweight documentation, or repetitive generation.
- Use `.codex/scripts/ollama-worker.ps1` from PowerShell with `-Prompt` and `-Model`. The default model is `gpt-oss:20b` for complex code analysis and implementation proposals; use `gemma4:12b` for lightweight tasks and documentation.
- Send only the minimum necessary context. Never assume Ollama can inspect project files. Do not delegate work that requires Unity MCP or unsupplied live project context, or high-impact architectural decisions without Codex review.
- Use `-NoLog` for sensitive prompts. Review every response and verify suggestions against the actual project before integrating them.
- Never execute model-generated output or allow Ollama to modify Unity files. If Ollama is unavailable or fails, continue without delegation.

### Reviewing Ollama Output

- Treat Ollama responses as untrusted advisory material, not authoritative project documentation.
- Require responses to distinguish verified facts, assumptions, and recommendations.
- Do not accept invented Unity APIs, methods, properties, serialized fields, or package capabilities.
- Code proposals must identify relevant dependencies and the expected Unity version.
- Prefer focused analysis, code review, and test-case generation over generic code generation.
- Codex must verify every proposed API against project source or official package documentation.
- Reject suggestions that conflict with the existing architecture, project constraints, or frozen chain restriction.
- Never execute generated code or apply generated changes without Codex review.

## Project File Organization

- All newly created Unity project files and assets must be organized under `Assets/LoadStable/`.
- This applies to scripts, scenes, prefabs, materials, shaders, textures, sprites, models, animations, ScriptableObjects, audio, UI assets, and all other Unity resources.
- Create appropriate subfolders based on asset type and functionality. Keep related assets together and avoid placing new project assets directly in the `Assets/` root.
- Preserve the existing project organization. Do not move, rename, or reorganize existing files unless explicitly requested.
- Preserve Unity `.meta` files and GUID references when creating or changing assets.
- Keep development tooling, temporary files, backups, and logs outside `Assets/LoadStable/`; use the existing `.codex/` structure where appropriate.

## Documentation Maintenance

- Update relevant documentation under `.codex/docs/` when significant implementation or architectural decisions occur.
- Keep implementation and testing status current.
- Record important technical decisions and their rationale in `.codex/docs/DECISION_LOG.md`.
- Never mark a feature verified without corresponding evidence, and distinguish Editor, Build, and Quest 3 device verification.
