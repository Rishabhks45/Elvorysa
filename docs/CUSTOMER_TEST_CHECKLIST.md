# Customer UI acceptance checklist (not executed)
Run dotnet build and dotnet run using .NET 10. All data is in the current Blazor circuit.
1. As admin, create an active product with mapped specifications and at least two SKU options; upload an image and save. Navigate to the storefront in the SAME tab. Verify active product, category, brand, image and current price. Draft/inactive products should not appear. A separate preview tab has independent demo state.
2. Search by name, SKU, brand or mapped values. Filter category descendants, brand, price and attributes. Check combined variant filters match a single SKU. Clear and change filters.
3. Open seeded lipstick and serum. Select distinct options; check SKU, price, available stock and image. Add both variants to bag and click the bag alert. Confirm separate lines, quantity controls and insufficient-stock handling.
4. Add products to comparison (maximum four), compare mapped specifications and remove one. Visit product pages, verify recent list, clear it.
5. Sign in as a demo customer; submit a rating and review. Reject duplicate/invalid reviews. Check rating display. Reviews are local; not moderated or verified-purchase-only.
6. Open rewards. Redeem GLOWGIFT500 once; reject repeat. Use wallet and loyalty points during checkout, apply GLOW10, verify total and remaining balance. No real money or payment processing.
7. Place order with valid fictional address and phone. Confirm SKU stock decreased, cart cleared, order snapshots preserve variant, unit price and address. Check history after product price changes/deletion.
8. Check mobile layout, keyboard interactions and custom selects. Refresh/reconnect resets demo state. No production authentication, account isolation, persistent storage or transaction guarantees.
