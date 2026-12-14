---
description: "Apply when adding or updating CSS for the Blazor WebUI; use the shared radius scale."
applyTo: "src/WebUI/blazorwasm/**/*.css"
---

# Shared Radius Scale

- Use `--radius-xs`, `--radius-sm`, `--radius-md`, or `--radius-lg` from `src/WebUI/blazorwasm/LHA.BlazorWasm.App/wwwroot/css/app.css` for ordinary corners; do not add literal pixel or rem radii in component CSS.
- Use `--radius-full` for pill-shaped controls and `--radius-circle` for circular elements.
- If a component needs a semantic radius variable, define it as an alias to a shared token rather than adding another numeric value.
- Keep Bootstrap radius variables mapped to the shared scale, and preserve intentional zero-radius or inherited edges.
- Use `--active-color`, `--active-color-rgb`, `--active-color-glow`, and `--active-color-soft` from `app.css` for interactive active, selected, and focus states; do not hard-code component-specific accent colors for those states.
- Keep semantic success, warning, and error colors separate from the shared active color.