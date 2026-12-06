// Mock data for the layout prototypes only (seeded from the challenge's sample JSON).
// The real app reads this from the API; nothing here is application code.
window.CATALOG = {
  categories: [
    { id: 1, name: "Print Products", parentId: null },
    { id: 2, name: "Business", parentId: 1 },
    { id: 3, name: "Business Essentials", parentId: 2 },
    { id: 4, name: "Marketing Materials", parentId: 2 },
    { id: 5, name: "Publishing & Custom", parentId: 1 },
    { id: 6, name: "Publishing & Stationery", parentId: 5 },
    { id: 7, name: "Specialty & Custom", parentId: 5 }
  ],
  products: [
    { id: 1, slug: "business-cards", name: "Business Cards", categoryId: 3, min: 15, max: 100, description: "Business cards in matte, gloss, or soft-touch finish.", image: "https://placehold.co/600x400/png?text=Business+Cards" },
    { id: 2, slug: "letterheads", name: "Letterheads", categoryId: 3, min: 25, max: 150, description: "Custom letterheads with logo on professional stock.", image: "https://placehold.co/600x400/png?text=Letterheads" },
    { id: 3, slug: "envelopes", name: "Envelopes", categoryId: 3, min: 20, max: 120, description: "Branded envelopes for correspondence and marketing.", image: "https://placehold.co/600x400/png?text=Envelopes" },
    { id: 4, slug: "flyers", name: "Flyers", categoryId: 4, min: 30, max: 250, description: "Full-color flyers for events, sales, and promos.", image: "https://placehold.co/600x400/png?text=Flyers" },
    { id: 5, slug: "brochures", name: "Brochures", categoryId: 4, min: 40, max: 300, description: "Tri-fold brochures with custom layouts and finishes.", image: "https://placehold.co/600x400/png?text=Brochures" },
    { id: 6, slug: "postcards", name: "Postcards", categoryId: 4, min: 20, max: 180, description: "Double-sided postcards for direct mail or handouts.", image: "https://placehold.co/600x400/png?text=Postcards" },
    { id: 7, slug: "books", name: "Books", categoryId: 6, min: 100, max: 1000, description: "Perfect- or spiral-bound books, manuals, and guides.", image: "https://placehold.co/600x400/png?text=Books" },
    { id: 8, slug: "journals", name: "Journals", categoryId: 6, min: 45, max: 250, description: "Custom journals with lined or blank pages.", image: "https://placehold.co/600x400/png?text=Journals" },
    { id: 9, slug: "calendars", name: "Calendars", categoryId: 6, min: 30, max: 220, description: "Wall and desk calendars with custom branding.", image: "https://placehold.co/600x400/png?text=Calendars" },
    { id: 10, slug: "certificates", name: "Certificates", categoryId: 7, min: 20, max: 80, description: "Award certificates on textured stock with foil.", image: "https://placehold.co/600x400/png?text=Certificates" },
    { id: 11, slug: "wall-art", name: "Wall Art", categoryId: 7, min: 60, max: 300, description: "Canvas and framed prints for interior decor.", image: "https://placehold.co/600x400/png?text=Wall+Art" }
  ]
};

// Tree helpers shared by both prototypes. The same rules live in the backend Domain (DD-01).
window.Tree = {
  MAX_DEPTH: 10,
  children(cats, id) { return cats.filter(c => c.parentId === id).sort((a, b) => a.name.localeCompare(b.name)); },
  byId(cats, id) { return cats.find(c => c.id === id); },
  depth(cats, id) { let d = 0, n = this.byId(cats, id); while (n) { d++; n = this.byId(cats, n.parentId); } return d; },
  height(cats, id) { const k = this.children(cats, id); return 1 + (k.length ? Math.max(...k.map(c => this.height(cats, c.id))) : 0); },
  descendants(cats, id) { return this.children(cats, id).flatMap(c => [c.id, ...this.descendants(cats, c.id)]); },
  path(cats, id) { const p = []; let n = this.byId(cats, id); while (n) { p.unshift(n); n = this.byId(cats, n.parentId); } return p; },
  price(p) { return `$${p.min} – $${p.max}`; }
};
