/* Stands in for Node's "crypto" module, which bcryptjs imports but never uses in a Worker: it takes random bytes from globalThis.crypto.getRandomValues first.
   wrangler.jsonc → alias points "crypto" here, so the bundle has no import Cloudflare could refuse without nodejs_compat. */
export default {};
