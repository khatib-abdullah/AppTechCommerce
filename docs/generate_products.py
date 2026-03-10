#!/usr/bin/env python3
"""
Generate fake product CSV for AppTechCommerce import testing.

Usage:
    python generate_products.py 500
    python generate_products.py 1000 --output products.csv
    python generate_products.py 200 --errors 10
"""

import argparse
import csv
import random
import sys
from datetime import datetime

# ── Vocabulary ──────────────────────────────────────────────────────────────

CATEGORIES = {
    "Electronics": {
        "prefix": "ELEC",
        "adjectives": ["Wireless", "Portable", "Smart", "Ultra", "Pro", "Slim", "Mini", "Compact"],
        "nouns": [
            "Headphones", "Earbuds", "Speaker", "Webcam", "Keyboard", "Mouse",
            "Monitor", "Charger", "Power Bank", "USB Hub", "Microphone", "Smartwatch",
            "Tablet Stand", "Cable Manager", "LED Strip", "Desk Fan",
        ],
        "price_range": (9.99, 999.99),
        "stock_range": (10, 500),
    },
    "Home": {
        "prefix": "HOME",
        "adjectives": ["Ergonomic", "Adjustable", "Foldable", "Bamboo", "Modern", "Classic"],
        "nouns": [
            "Desk Lamp", "Office Chair", "Bookshelf", "Storage Box", "Wall Clock",
            "Photo Frame", "Curtain Rod", "Doormat", "Laundry Basket", "Shoe Rack",
            "Mirror", "Candle Holder", "Throw Pillow", "Blanket", "Table Runner",
        ],
        "price_range": (12.00, 499.00),
        "stock_range": (20, 800),
    },
    "Sports": {
        "prefix": "SPORT",
        "adjectives": ["Pro", "Elite", "Ultra-Light", "Heavy-Duty", "Waterproof", "Breathable"],
        "nouns": [
            "Running Shoes", "Yoga Mat", "Resistance Band", "Dumbbell Set", "Foam Roller",
            "Jump Rope", "Water Bottle", "Gym Bag", "Knee Brace", "Cycling Gloves",
            "Swim Goggles", "Tennis Racket", "Basketball", "Protein Shaker", "Ankle Weights",
        ],
        "price_range": (8.99, 299.99),
        "stock_range": (50, 1000),
    },
    "Books": {
        "prefix": "BOOK",
        "adjectives": ["Complete", "Essential", "Definitive", "Practical", "Modern", "Advanced"],
        "nouns": [
            "Programming Guide", "Design Handbook", "Architecture Reference", "Data Science Manual",
            "Business Strategy", "Leadership Playbook", "UX Design Workbook", "SQL Bible",
            "DevOps Handbook", "Machine Learning Primer", "Cloud Computing Guide",
        ],
        "price_range": (14.99, 79.99),
        "stock_range": (30, 400),
    },
    "Kitchen": {
        "prefix": "KITCH",
        "adjectives": ["Stainless", "Non-Stick", "Ceramic", "Cast Iron", "Tempered", "Bamboo"],
        "nouns": [
            "Frying Pan", "Cutting Board", "Knife Set", "Mixing Bowl", "Colander",
            "Coffee Grinder", "Blender", "Toaster", "Air Fryer", "Rice Cooker",
            "Salad Spinner", "Spice Rack", "Measuring Cups", "Oven Mitt", "Peeler",
        ],
        "price_range": (7.99, 349.99),
        "stock_range": (25, 600),
    },
    "Garden": {
        "prefix": "GARD",
        "adjectives": ["Heavy-Duty", "Foldable", "Retractable", "Solar", "Waterproof", "Rust-Proof"],
        "nouns": [
            "Hose Reel", "Garden Gloves", "Pruning Shears", "Watering Can", "Plant Pot",
            "Soil Thermometer", "Bird Feeder", "Compost Bin", "Lawn Edger", "Sprinkler",
            "Seed Tray", "Plant Labels", "Garden Kneeler", "Weed Puller", "Solar Light Set",
        ],
        "price_range": (6.99, 199.99),
        "stock_range": (15, 700),
    },
    "Beauty": {
        "prefix": "BEAU",
        "adjectives": ["Organic", "Vegan", "Hypoallergenic", "Luxury", "Natural", "Premium"],
        "nouns": [
            "Face Serum", "Eye Cream", "Lip Balm", "Sunscreen SPF50", "Moisturiser",
            "Shampoo Bar", "Hair Mask", "Body Scrub", "Facial Cleanser", "Toner",
            "Nail Polish Set", "Makeup Brush Set", "Jade Roller", "Face Mask", "Body Lotion",
        ],
        "price_range": (5.99, 149.99),
        "stock_range": (40, 900),
    },
}

DESCRIPTION_TEMPLATES = [
    "{adj} {noun} designed for everyday use. Durable, reliable, and backed by a 1-year warranty.",
    "High-quality {noun} with {adj} finish. Perfect for home or office use.",
    "Our best-selling {adj} {noun} — trusted by over 10,000 customers.",
    "{adj} {noun} featuring premium materials and ergonomic design.",
    "Compact and lightweight {noun}. Ideal for travel and daily use.",
    "Eco-friendly {adj} {noun} made from sustainable materials.",
    "Professional-grade {noun} with {adj} construction and long-lasting performance.",
    "{adj} {noun} — the perfect gift for any occasion.",
]

SIZES = ["S", "M", "L", "XL", "28cm", "30cm", "1L", "500ml", "2kg", "10W", "60fps", "4K"]


def round_price(value: float) -> float:
    """Round to .99, .95, .50, .00 endings like real retail prices."""
    endings = [0.99, 0.95, 0.50, 0.00]
    base = int(value)
    ending = random.choice(endings)
    result = base + ending
    return max(result, 0.01)


def generate_sku(prefix: str, index: int) -> str:
    suffix = random.choice(SIZES + ["SET", "PRO", "PLUS", "MAX"])
    return f"{prefix}-{index:05d}-{suffix}"


def generate_description(adj: str, noun: str) -> str:
    template = random.choice(DESCRIPTION_TEMPLATES)
    return template.format(adj=adj, noun=noun)


def generate_row(index: int) -> dict:
    category_name = random.choice(list(CATEGORIES.keys()))
    cat = CATEGORIES[category_name]

    adj  = random.choice(cat["adjectives"])
    noun = random.choice(cat["nouns"])
    name = f"{adj} {noun}"

    # Occasionally append a size/variant to avoid duplicate names
    if random.random() < 0.3:
        name += f" {random.choice(SIZES)}"

    sku   = generate_sku(cat["prefix"], index)
    price = round_price(random.uniform(*cat["price_range"]))
    stock = random.randint(*cat["stock_range"])
    desc  = generate_description(adj, noun) if random.random() < 0.85 else ""

    return {"name": name, "sku": sku, "price": price, "stock": stock, "description": desc}


def generate_error_rows(count: int) -> list[dict]:
    """Return intentionally invalid rows to exercise error handling."""
    error_templates = [
        # Empty name
        {"name": "", "sku": "ERR-NONAME-001", "price": 9.99, "stock": 10, "description": "Empty name"},
        # Price too low
        {"name": "Zero Price Item", "sku": "ERR-PRICE-001", "price": 0.00, "stock": 10, "description": "Price is 0"},
        # Negative stock
        {"name": "Negative Stock Item", "sku": "ERR-STOCK-001", "price": 9.99, "stock": -1, "description": "Negative stock"},
        # Non-numeric price — injected as raw string, handled specially
        {"name": "Bad Price Item", "sku": "ERR-PRICE-002", "price": "not-a-number", "stock": 10, "description": ""},
    ]
    selected = []
    for i in range(count):
        template = dict(error_templates[i % len(error_templates)])
        # Make SKU unique per error row
        template["sku"] = f"{template['sku'][:-3]}{i+1:03d}"
        selected.append(template)
    return selected


def main():
    parser = argparse.ArgumentParser(description="Generate fake product CSV for import testing.")
    parser.add_argument("count", type=int, help="Number of valid product rows to generate")
    parser.add_argument("--output", "-o", default="", help="Output file path (default: products_<count>.csv)")
    parser.add_argument("--errors", "-e", type=int, default=0, metavar="N",
                        help="Append N intentionally invalid rows to test error handling")
    parser.add_argument("--seed", type=int, default=None, help="Random seed for reproducible output")
    args = parser.parse_args()

    if args.count < 1:
        print("error: count must be >= 1", file=sys.stderr)
        sys.exit(1)

    if args.seed is not None:
        random.seed(args.seed)

    output_path = args.output or f"products_{args.count}.csv"

    valid_rows  = [generate_row(i + 1) for i in range(args.count)]
    error_rows  = generate_error_rows(args.errors) if args.errors > 0 else []

    # Shuffle error rows in among valid rows for realism
    all_rows = valid_rows[:]
    if error_rows:
        positions = sorted(random.sample(range(len(all_rows) + len(error_rows)), len(error_rows)))
        for pos, err in zip(positions, error_rows):
            all_rows.insert(pos, err)

    with open(output_path, "w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        writer.writerow(["Name", "SKU", "Price", "Stock", "Description"])
        for row in all_rows:
            writer.writerow([
                row["name"],
                row["sku"],
                row["price"],
                row["stock"],
                row.get("description", ""),
            ])

    total = len(all_rows)
    print(f"Generated {output_path}")
    print(f"  Valid rows  : {args.count}")
    print(f"  Error rows  : {args.errors}")
    print(f"  Total rows  : {total}")
    print(f"  Generated at: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")


if __name__ == "__main__":
    main()
