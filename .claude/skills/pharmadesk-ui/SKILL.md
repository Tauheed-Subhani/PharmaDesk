---
name: pharmadesk-ui
description: Use whenever you create or change any PharmaDesk view, partial, view component, CSS or UI component (pages, cards, forms, tables, navbar, toasts, emails' look). Defines the design system and the rules against generic "AI template" design.
---

# PharmaDesk UI rules

Goal: a calm, trustworthy, modern pharmacy storefront and clean back-office screens.
It must look designed by a person, not generated from a template. Bootstrap is only the base layer.

## Design tokens (the only source of colour, type, spacing)
Define once in `wwwroot/css/style.css`. Never hard-code colours, fonts or radii in views.
```css
:root {
  --brand: #0f766e;  --brand-dark: #0b5a54;  --brand-soft: #e3f1ef;
  --bg: #f7f6f2;     --surface: #ffffff;
  --text: #1c2b2a;   --muted: #61706e;       --border: #e3e6e2;
  --danger: #b42318; --warning: #b54708;     --success: #067647;  --info: #175cd3;
  --radius: 12px;    --radius-sm: 8px;
  --shadow: 0 1px 2px rgba(28,43,42,.06), 0 4px 12px rgba(28,43,42,.04);
  --font-display: "IBM Plex Serif", Georgia, serif;
  --font-body: "IBM Plex Sans", system-ui, sans-serif;
}
```
- Spacing scale only: 4, 8, 12, 16, 24, 32, 48, 64 px.
- Type: display font for the hero and page titles only. Body font for everything else, including tables, buttons and numbers. Sizes: 14 (tables), 16 (body), 20, 28, 40.
- Colour use: brand teal for primary actions and links, neutrals for everything else, status colours only for status. No other accent colours.

## Layout and hierarchy
- One clear focal point per screen. Show hierarchy with size, weight and whitespace, not with boxes and borders everywhere.
- Use a card only when it groups real content. Do not wrap every section in a card.
  The one exception is the admin, pharmacist and staff pages: they use white `.admin-card` boxes on a grey page (`admin-body`). Never use them on customer pages.
- One shadow level (`--shadow`). Prefer a 1px border or nothing over extra shadows.
- Align to a grid. Left-align text and tables. Do not centre every section.
- Generous whitespace. Never cramped.

## Things that make an app look AI-generated. Do NOT do these
- Purple/blue gradients, gradient text, glowing blobs.
- Glassmorphism anywhere except the navbar (the one agreed place). Glass only goes on top of a picture or scrolling content, uses the `--glass-*` tokens, and falls back to the solid look (`@supports` and `prefers-reduced-transparency`). Never on forms, tables, cards or order pages.
- Emoji used as icons. Use Bootstrap Icons only, one size and style.
- A row of three identical feature cards with icons in coloured circles as the main page content.
- Big rounded-everything, huge soft shadows, pill buttons everywhere.
- Placeholder content: lorem ipsum, "John Doe", "Feature 1", fake testimonials, fake statistics.
- Hover animations that bounce or glow. A small, purposeful lift (translateY up to -4px, scale up to 1.03) with ease-out under 300 ms is allowed on cards and tiles; buttons get a press (scale 0.97). Motion uses the `--ease-out` / `--ease-in-out` tokens, transform and opacity only, and every animation is switched off under `prefers-reduced-motion`.
- Inter/Roboto/Arial (or Poppins, DM Sans, Manrope, Plus Jakarta Sans, Figtree) as the visible font. Use the fonts above.
- Spaced-out capital-letter labels, "->" arrow icons on buttons or "see more" links (back links keep theirs), shine sweeps and floating decorative icons.

## Content rules
- Real medicine names, realistic prices (Rs.), real strengths. Plain, human microcopy ("Your order is on the way", not "Operation successful").
- Same wording everywhere: Log in, Create account, Add to cart, Approve, Reject.
- Only prescription medicines show the red "Prescription required" badge (`_PrescriptionBadge`).
- Medicine images only through `_MedicineImage`. No image = grey box saying "No image available", same size as the image (4:3).

## Required states on every screen
- Empty (what is missing and what to do next), loading (spinner or skeleton for AJAX), error (clear message, no stack traces), success (toast).
- Buttons: visible hover, focus and disabled states. Forms: inline validation messages next to the field.

## Responsive and accessibility
- Design for 375 px first. No horizontal scroll. Tap targets at least 44 px.
- Text contrast at least 4.5:1. Every input has a label. Icons that act as buttons have an aria-label.

## Before finishing any UI task, check
1. Does every colour, font and spacing value come from the tokens?
2. Any item from the "Do NOT" list present? Remove it.
3. Are empty, loading and error states done?
4. Does it work at 375 px?
5. Would a person looking at it say "template"? If yes, simplify: remove a border, a shadow, an icon, or a section.
Then list what you changed and which of these checks you verified.
