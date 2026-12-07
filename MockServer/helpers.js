const fs = require('fs');
const { ENCODING, JSON_INDENT, DATA_DIR, HEADERS } = require('./constants');

// ---------- Files ----------

const readJson = (file, fallback) => {
  try {
    return JSON.parse(fs.readFileSync(file, ENCODING));
  } catch {
    return fallback;
  }
};

const writeJson = (file, data) => {
  fs.mkdirSync(DATA_DIR, { recursive: true });
  fs.writeFileSync(file, JSON.stringify(data, null, JSON_INDENT));
};

// ---------- Numbers ----------

const roundTo = (value, decimals) => {
  const factor = 10 ** decimals;
  return Math.round(value * factor) / factor;
};

const randomOffset = range => (Math.random() - 0.5) * range;

// ---------- HTTP ----------

const send = (res, status, body) => {
  res.writeHead(status, HEADERS.JSON);
  res.end(JSON.stringify(body));
};

const readBody = req => new Promise((resolve, reject) => {
  let data = '';
  req.on('data', chunk => { data += chunk; });
  req.on('end', () => {
    try {
      resolve(JSON.parse(data));
    } catch (error) {
      reject(error);
    }
  });
});

const routeKey = (method, url) => `${method} ${url}`;

const logRequest = req => console.log(`${new Date().toLocaleTimeString()} ${req.method} ${req.url}`);

module.exports = {
  readJson,
  writeJson,
  roundTo,
  randomOffset,
  send,
  readBody,
  routeKey,
  logRequest
};
