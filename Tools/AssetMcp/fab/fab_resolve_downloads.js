// Run in the DevTools console (or a browser-automation javascript tool) on any https://www.fab.com page
// while the user is signed in. It resolves short-lived signed download URLs for free listings, using the
// same internal endpoints the Fab "Download" dialog calls. It never purchases, adds to library or changes
// account settings. Output: one line per asset, "slug<TAB>listingUid<TAB>fileName<TAB>url".
// Signed URLs expire about 10 minutes after they are issued: download them immediately (fab_stage.py).
//
// Edit LISTINGS (slug -> listing uid; the uid is the last part of https://www.fab.com/listings/<uid>)
// and PREFERENCE (first match wins) before running.
const LISTINGS = {
  // "large_ice_cliff": "57a50abd-8f5d-4110-b060-f8685a64a0d0",
};
const PREFERENCE = [/_mid\.glb$/, /_high\.glb$/, /_low\.glb$/];

const json = (url) => fetch(url, { headers: { accept: "application/json" } }).then((r) => {
  if (!r.ok) throw new Error(url + " -> " + r.status);
  return r.json();
});

const lines = await Promise.all(Object.entries(LISTINGS).map(async ([slug, uid]) => {
  try {
    const listing = await json(`/i/listings/${uid}`);
    const freeTiers = (listing.licenses || []).filter((l) => l.priceTier && l.priceTier.price === 0).map((l) => l.slug);
    if (!freeTiers.length) return `${slug}\t${uid}\tSKIP_NOT_FREE\t`;
    const formats = await json(`/i/listings/${uid}/asset-formats/converted-files`);
    const files = formats.files || [];
    const pick = PREFERENCE.map((re) => files.find((f) => re.test(f.name))).find(Boolean);
    if (!pick) return `${slug}\t${uid}\tSKIP_NO_GLB\t${files.map((f) => f.name).join(";")}`;
    const info = await json(`/i/listings/${uid}/asset-formats/converted-files/files/${pick.uid}/download-info`);
    return `${slug}\t${uid}\t${pick.name}\t${info.downloadInfo[0].downloadUrl}`;
  } catch (error) {
    return `${slug}\t${uid}\tERROR\t${error}`;
  }
}));
lines.join("\n");
