import http from 'k6/http';
import { check, sleep, group } from 'k6';
import { Trend, Rate } from 'k6/metrics';

/**
 * FHub Production/Staging Load Test Script (k6)
 * Measures end-to-end performance across all 8 microservices + PgBouncer + 7 PostgreSQL LXCs + Qdrant Cloud.
 *
 * Usage:
 *   k6 run scripts/load-test-k6.js
 *   k6 run -e BASE_URL=https://api.fhub.com.vn -e TEST_EMAIL=student@fhub.com.vn -e TEST_PASSWORD=... scripts/load-test-k6.js
 *   k6 run -e TARGET_VUS=100 -e HOLD_DURATION=90s scripts/load-test-k6.js
 */

const BASE_URL = (__ENV.BASE_URL || 'https://api.fhub.com.vn').replace(/\/+$/, '');
const TEST_EMAIL = __ENV.TEST_EMAIL || '';
const TEST_PASSWORD = __ENV.TEST_PASSWORD || '';
const PROFILE = (__ENV.PROFILE || 'prod').toLowerCase(); // 'smoke' | 'standard' | 'prod'
const TARGET_VUS = Number(__ENV.TARGET_VUS || (PROFILE === 'prod' ? 100 : 50));
const HOLD_DURATION = __ENV.HOLD_DURATION || (PROFILE === 'prod' ? '60s' : '60s');

// Custom per-group latency trends for clean RP3 / RP5 reporting
const feedReadDuration = new Trend('fhub_feed_read_duration', true);
const aiSearchDuration = new Trend('fhub_ai_search_duration', true);
const authApiDuration = new Trend('fhub_auth_api_duration', true);
const errorRate = new Rate('fhub_error_rate');

const AI_QUERIES = [
  'kubernetes minikube pod',
  'cau truc du lieu giai thuat CSD201',
  'kinh nghiem thuc tap OJT FPT',
  'react typescript frontend',
  'database postgresql index',
];

const stagesByProfile = {
  smoke: [
    { duration: '10s', target: 10 },
    { duration: '20s', target: 10 },
    { duration: '10s', target: 0 },
  ],
  standard: [
    { duration: '20s', target: Math.max(10, Math.floor(TARGET_VUS / 2)) },
    { duration: HOLD_DURATION, target: TARGET_VUS },
    { duration: '15s', target: 0 },
  ],
  // Production-grade profile: Warm-up -> Normal Peak (50 VUs) -> Spike Peak (100 VUs) -> Hold -> Cool-down (~3m)
  prod: [
    { duration: '25s', target: Math.floor(TARGET_VUS * 0.5) }, // Ramp-up to 50 VUs
    { duration: '45s', target: Math.floor(TARGET_VUS * 0.5) }, // Sustained normal load (50 VUs)
    { duration: '25s', target: TARGET_VUS },                   // Ramp-up to Prod Peak (100 VUs)
    { duration: HOLD_DURATION, target: TARGET_VUS },           // Sustained Prod Peak (100 VUs)
    { duration: '20s', target: 0 },                            // Graceful cool-down
  ],
};

export const options = {
  stages: stagesByProfile[PROFILE] || stagesByProfile.prod,
  thresholds: {
    http_req_failed: ['rate<0.01'],
    fhub_error_rate: ['rate<0.01'],
    fhub_feed_read_duration: ['p(95)<1500'],
    fhub_auth_api_duration: ['p(95)<1500'],
    fhub_ai_search_duration: ['p(95)<3000'],
  },
};

// Login once before VUs start to obtain a real JWT for authenticated microservices
export function setup() {
  if (!TEST_EMAIL || !TEST_PASSWORD) {
    console.log('Running in public-only mode (set TEST_EMAIL & TEST_PASSWORD to include authenticated endpoints).');
    return { token: null, userId: null };
  }

  const loginRes = http.post(
    `${BASE_URL}/api/auth/login`,
    JSON.stringify({ email: TEST_EMAIL, password: TEST_PASSWORD }),
    {
      headers: { 'Content-Type': 'application/json' },
      tags: { group: 'auth_setup' },
    }
  );

  if (loginRes.status === 200) {
    try {
      const body = loginRes.json();
      const data = body.data || body;
      const token = data.accessToken || data.token || null;
      const userId = data.user?.userId || data.userId || null;
      console.log(`Authenticated setup OK (userId=${userId}). Testing all 8 microservices.`);
      return { token, userId };
    } catch (e) {
      console.warn(`Could not parse login response: ${e}`);
    }
  } else {
    console.warn(`Login returned HTTP ${loginRes.status}; continuing with public endpoints.`);
  }
  return { token: null, userId: null };
}

export default function (data) {
  const roll = Math.random();

  // 1. Feed & Academic Read (~65% traffic): Taxonomy + Content
  if (roll < 0.65) {
    group('feed_read', () => {
      const endpoints = [
        `${BASE_URL}/api/courses?pageSize=20`,
        `${BASE_URL}/api/semantic-tags`,
        `${BASE_URL}/api/content/questions?pageSize=15`,
      ];
      const url = endpoints[Math.floor(Math.random() * endpoints.length)];
      const res = http.get(url, { tags: { api_group: 'feed_read' } });
      feedReadDuration.add(res.timings.duration);
      const ok = check(res, { 'feed_read status 200': (r) => r.status === 200 });
      errorRate.add(!ok);
    });
  }
  // 2. Semantic AI Search (~5% realistic traffic): AI NLP Service + Qdrant Cloud
  else if (roll < 0.70) {
    group('ai_search', () => {
      const q = AI_QUERIES[Math.floor(Math.random() * AI_QUERIES.length)];
      const res = http.post(
        `${BASE_URL}/api/ai/search`,
        JSON.stringify({ query: q, limit: 5 }),
        {
          headers: { 'Content-Type': 'application/json' },
          tags: { api_group: 'ai_search' },
        }
      );
      aiSearchDuration.add(res.timings.duration);
      const ok = check(res, { 'ai_search status 200': (r) => r.status === 200 });
      errorRate.add(!ok);
    });
  }
  // 3. Authenticated Cross-Service APIs (~30% traffic): Profile + Content Articles + Interaction + Communication + Governance
  else if (data && data.token) {
    group('authenticated_api', () => {
      const headers = { Authorization: `Bearer ${data.token}` };
      const uid = data.userId || 3;
      const authUrls = [
        `${BASE_URL}/api/content/articles?pageSize=10`,
        `${BASE_URL}/api/profiles/${uid}`,
        `${BASE_URL}/api/bookmarks`,
        `${BASE_URL}/api/communication/notifications?pageSize=10`,
        `${BASE_URL}/api/manual-verifications/user/${uid}`,
      ];
      const url = authUrls[Math.floor(Math.random() * authUrls.length)];
      const res = http.get(url, { headers, tags: { api_group: 'authenticated_api' } });
      authApiDuration.add(res.timings.duration);
      const ok = check(res, { 'auth_api status 200': (r) => r.status === 200 });
      errorRate.add(!ok);
    });
  } else {
    // Fallback if no credentials provided
    group('feed_read', () => {
      const res = http.get(`${BASE_URL}/api/courses?pageSize=20`, { tags: { api_group: 'feed_read' } });
      feedReadDuration.add(res.timings.duration);
      const ok = check(res, { 'feed_read status 200': (r) => r.status === 200 });
      errorRate.add(!ok);
    });
  }

  // Realistic student think time (0.5s - 1.2s)
  sleep(0.5 + Math.random() * 0.7);
}
