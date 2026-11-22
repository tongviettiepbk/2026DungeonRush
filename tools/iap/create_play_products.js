// Tạo gói in-app (one-time product) trên Google Play cho Dungeon bằng Android Publisher API MỚI (monetization.onetimeproducts).
// App này bị Play chặn API cũ inappproducts ("Please migrate to the new publishing API").
// Chạy: node tools/iap/create_play_products.js <key.json>          → chỉ in danh sách (chạy thử)
//       node tools/iap/create_play_products.js <key.json> --apply [--only=sku]  → tạo thật + kích hoạt, gói đã có thì bỏ qua
// Service account phải có quyền "Manage store presence" của app trên Play Console.
// Consumable / NonConsumable do code game quyết định (IapController.NonConsumableIds), Play không phân biệt.
const { GoogleAuth } = require('../../server/functions/node_modules/google-auth-library');

const PKG = 'com.zone.dungeon.duck.quack.slash';
const APP = 'https://androidpublisher.googleapis.com/androidpublisher/v3/applications/' + PKG;
const OPTION_ID = 'default';
const LANG = 'en-US';

// Giá khớp StaticShopData.DEFAULT_PRICES; 2 gói Mining user chốt 2026-11-14.
const PRODUCTS = [
  ['tnt.noads', 4.99, 'No Ads', 'Remove forced ads forever.'],
  ['tnt.battlepass', 9.99, 'Premium Battle Pass', 'Unlock the premium reward track of the Battle Pass.'],
  ['tnt.lifetimeboost', 4.99, 'Lifetime Boost', 'Permanent experience boost.'],
  ['tnt.resourcepack', 4.99, 'Resource Pack', '1200 loot, 750 bones and 400 gems.'],
  ['tnt.gem1', 0.99, '100 Gems', 'A handful of gems.'],
  ['tnt.gem2', 2.49, '255 Gems', 'A pouch of gems.'],
  ['tnt.gem3', 4.99, '520 Gems', 'A bag of gems.'],
  ['tnt.gem4', 9.99, '1100 Gems', 'A box of gems.'],
  ['tnt.gem5', 24.99, '2700 Gems', 'A chest of gems.'],
  ['tnt.gem6', 49.99, '5500 Gems', 'A vault of gems.'],
  ['tnt.dungeonkeys', 1.99, 'Dungeon Keys', 'Extra keys to enter dungeons.'],
  ['tnt.starterpack', 1.99, 'Starter Pack', '500 gems and 300 loot to start your adventure.'],
  ['tnt.epicpack', 9.99, 'Epic Pack', '2400 gems, 1500 loot and 750 bones.'],
  ['tnt.deal_tiny', 0.99, 'Daily Deal - Tiny', 'Tiny daily deal.'],
  ['tnt.deal_small', 2.49, 'Daily Deal - Small', 'Small daily deal.'],
  ['tnt.deal_medium', 9.99, 'Daily Deal - Medium', 'Medium daily deal.'],
  ['tnt.deal_large', 24.99, 'Daily Deal - Large', 'Large daily deal.'],
  ['tnt.chestbundle_legendary', 19.99, 'Legendary Chest Bundle', 'A bundle of legendary chests.'],
  ['tnt.chestbundle_mythic', 29.99, 'Mythic Chest Bundle', 'A bundle of mythic chests.'],
  ['tnt.offer_099', 0.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_199', 1.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_299', 2.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_499', 4.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_999', 9.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_1499', 14.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_1999', 19.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_2999', 29.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_4999', 49.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.offer_9999', 99.99, 'Weapon Offer', 'Special weapon offer.'],
  ['tnt.mining_offer', 4.99, 'Mining Offer', '600 gems, 17 drills, 17 golden pickaxes and 55 pickaxes.'],
  ['tnt.mining_offer_large', 19.99, 'Mining Offer - Large', '3200 gems, 100 drills, 100 golden pickaxes and 330 pickaxes.'],
];

// USD → Money {currencyCode, units, nanos}
function usdMoney(usd) {
  const micros = Math.round(usd * 1e6);
  return { currencyCode: 'USD', units: String(Math.floor(micros / 1e6)), nanos: (micros % 1e6) * 1000 };
}

(async () => {
  const key = process.argv[2];
  const apply = process.argv.includes('--apply');
  const onlyArg = process.argv.find(a => a.startsWith('--only='));
  const only = onlyArg ? onlyArg.slice(7) : null;
  if (!key) { console.log('Thiếu đường dẫn key.json'); process.exit(1); }

  const auth = new GoogleAuth({ keyFile: key, scopes: ['https://www.googleapis.com/auth/androidpublisher'] });
  const client = await auth.getClient();
  const call = (method, url, data) => client.request({ method, url, data, validateStatus: () => true });

  // Gói đang có trên store
  const existing = new Set();
  let pageToken = '';
  do {
    const r = await call('GET', APP + '/oneTimeProducts?pageSize=100' + (pageToken ? '&pageToken=' + pageToken : ''));
    if (r.status !== 200 && r.status !== 204) { console.log('Không đọc được danh sách gói:', r.status, JSON.stringify(r.data)); process.exit(1); }
    ((r.data && r.data.oneTimeProducts) || []).forEach(p => existing.add(p.productId));
    pageToken = (r.data && r.data.nextPageToken) || '';
  } while (pageToken);
  console.log('Đang có trên store: ' + existing.size + ' gói' + (existing.size ? ' (' + [...existing].join(', ') + ')' : ''));

  const priceCache = {};
  let created = 0, skipped = 0, failed = 0;
  for (const [sku, usd, title, desc] of PRODUCTS) {
    if (only && sku !== only) continue;
    if (existing.has(sku)) { console.log('  bỏ qua (đã có) ' + sku); skipped++; continue; }
    if (!apply) { console.log('  sẽ tạo ' + sku + '  $' + usd + '  "' + title + '"'); continue; }

    // Quy giá USD ra giá từng nước theo bảng của Play
    if (!priceCache[usd]) {
      const c = await call('POST', APP + '/pricing:convertRegionPrices', { price: usdMoney(usd) });
      if (c.status !== 200) { console.log('  LỖI quy giá $' + usd + ' ' + c.status + ' ' + JSON.stringify(c.data)); failed++; continue; }
      priceCache[usd] = c.data;
    }
    const conv = priceCache[usd];
    const regional = Object.values(conv.convertedRegionPrices).map(p => ({ regionCode: p.regionCode, price: p.price, availability: 'AVAILABLE' }));
    const other = conv.convertedOtherRegionsPrice || {};

    const product = {
      packageName: PKG, productId: sku,
      listings: [{ languageCode: LANG, title, description: desc }],
      purchaseOptions: [{
        purchaseOptionId: OPTION_ID,
        buyOption: { legacyCompatible: true, multiQuantityEnabled: false },
        regionalPricingAndAvailabilityConfigs: regional,
        newRegionsConfig: { usdPrice: other.usdPrice || usdMoney(usd), eurPrice: other.eurPrice, availability: 'AVAILABLE' },
      }],
    };
    const q = '?allowMissing=true&updateMask=listings,purchaseOptions&regionsVersion.version=' + encodeURIComponent(conv.regionVersion.version);
    const r = await call('PATCH', APP + '/onetimeproducts/' + sku + q, product);
    if (r.status !== 200) { console.log('  LỖI tạo ' + sku + ' ' + r.status + ' ' + JSON.stringify(r.data)); failed++; continue; }

    // Gói mới tạo ở trạng thái nháp → kích hoạt purchase option để bán được
    const a = await call('POST', APP + '/oneTimeProducts/' + sku + '/purchaseOptions:batchUpdateStates',
      { requests: [{ activatePurchaseOptionRequest: { packageName: PKG, productId: sku, purchaseOptionId: OPTION_ID } }] });
    if (a.status !== 200) { console.log('  ĐÃ TẠO nhưng LỖI kích hoạt ' + sku + ' ' + a.status + ' ' + JSON.stringify(a.data)); failed++; continue; }
    console.log('  ĐÃ TẠO + kích hoạt ' + sku + '  $' + usd + '  (' + regional.length + ' nước)');
    created++;
  }
  console.log(apply ? `Xong: tạo ${created}, bỏ qua ${skipped}, lỗi ${failed}` : 'Chạy thử xong — thêm --apply để tạo thật');
})();
