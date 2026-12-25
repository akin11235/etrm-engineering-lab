# Colour options for the lesson page

The look of the page lives in [theme.css](../src/EngineeringLab.Api/wwwroot/theme.css). The colours are the `:root` token block at its top. This file keeps the palettes that have been tried, so one can be put back by pasting its block over the active one.

A token swap changes colours only. The sharp corners, ink borders, mono labels and fonts in the rest of `theme.css` belong to **Paper and vermilion**, so a palette tried with it will look like that style in other colours.

## Active: Paper and vermilion (chosen 2026-12-25)

A developer-console look: warm paper, ink borders, one hot accent.

| Role | Colour |
|---|---|
| Page background | `#F5F2EB` |
| Card and table surface | `#FDFCF9` |
| Ribbon, rail, recessed areas | `#EDE9DF` |
| Elevated neutral fill (the app panel) | `#E5E0D4` |
| Ink: text, borders, terminal | `#141413` |
| Muted text | `#57534E` |
| Dividers | `#D6D1C7` |
| Accent (primary buttons, check numbers, eyebrow), white text on it | `#C83E0B` |
| Connected: green, container, text | `#1F6E43`, `#E3F2EA`, `#144A2D` |
| Error red | `#B91C1C` |
| Terminal: surface, container, text | `#141413`, `#1F1E1C`, `#F5F2EB` |

Type: **Space Grotesk** for headings (display 40/44 weight 700, tracking -1px; headline 18/24 weight 600; title 15/20 weight 600), **IBM Plex Sans** for body (14/21) and labels (13/18, weight 600), **IBM Plex Mono** for code and small technical labels (12 to 13px, weight 500, 0.3px tracking when uppercase). The font files are bundled in `wwwroot/fonts/` so the page looks the same offline. All three are open licence (see `wwwroot/fonts/README.md`).

```css
:root {
  --bg:#F5F2EB; --card:#FDFCF9; --ribbon:#EDE9DF; --fill:#E5E0D4;
  --ink:#141413; --muted:#57534E; --line:#D6D1C7;
  --accent:#C83E0B; --red:#B91C1C; --amber:#B45309;
  --green:#1F6E43; --green-container:#E3F2EA; --green-text:#144A2D;
  --term:#141413; --term-container:#1F1E1C; --term-text:#F5F2EB;
  --teal:var(--accent); --green-ink:var(--green-text); --green-fill:var(--green-container); --recess:var(--ribbon);
  --rail-bg:var(--ribbon); --rail-line:var(--ink); --app-bg:var(--fill); --app-line:var(--ink);
}
```

## Green and crimson (tried 2026-12-24, replaced)

White rail and cards on a cool light grey, deep green for the task banner, status and floating button, crimson for the active tab and check numbers.

| Role | Colour |
|---|---|
| Page background | `#F8F9FB` |
| Cards, inactive tabs, table container | `#FFFFFF` with `#E0E3E5` border |
| Table header, recessed surfaces | `#F2F4F6` |
| Task banner and status pill | `#E6F4EF` fill, `#004231` border, `#003829` text |
| Rail active row | `#E6F4EF` fill, `#004231` border, `#003829` text |
| Terminal command box | `#101415` background, `#E0E3E5` text, `#1D2022` copy button |
| Active tab and accent (check numbers) | `#9F1239`, white text |
| Floating Open the app | `#004231`, white text |
| Text, muted, dividers | `#191C1E`, `#5C5F61`, `#E0E3E5` |
| App panel | `#E3EFEC` with `#B7D0CB` border |

```css
:root {
  --ink:#191C1E; --muted:#5C5F61; --line:#E0E3E5; --bg:#F8F9FB; --card:#fff;
  --teal:#004231; --green-ink:#003829; --green-fill:#E6F4EF; --recess:#F2F4F6;
  --accent:#9F1239; --term:#101415; --term-container:#1D2022; --term-text:#E0E3E5;
  --amber:#B45309; --red:#B91C1C; --ribbon:#F2F4F6; --fill:#E3EFEC;
  --green:#004231; --green-container:#E6F4EF; --green-text:#003829;
  --rail-bg:#fff; --rail-line:#E0E3E5; --app-bg:#E3EFEC; --app-line:#B7D0CB;
}
```

## Original slate (first version)

Cool white and slate with a teal accent and Inter or the system font.

```css
:root {
  --ink:#14181F; --muted:#4B5563; --line:#D5D9E0; --bg:#F4F5F7; --card:#fff;
  --amber:#B45309; --teal:#0F766E; --red:#B91C1C;
}
```
