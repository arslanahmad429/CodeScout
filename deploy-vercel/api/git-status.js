export default function handler(req, res) {
  res.setHeader('Access-Control-Allow-Origin', '*');
  res.setHeader('Access-Control-Allow-Methods', 'GET, OPTIONS');
  res.setHeader('Access-Control-Allow-Headers', 'Content-Type');

  if (req.method === 'OPTIONS') {
    return res.status(200).end();
  }

  return res.status(200).json({
    isGitRepository: true,
    currentBranch: "main",
    remoteTrackingBranch: "origin/main",
    hasRemoteDrift: false,
    behindCount: 0,
    aheadCount: 0,
    lastFetchTimestamp: new Date().toISOString(),
    driftNotice: null
  });
}
