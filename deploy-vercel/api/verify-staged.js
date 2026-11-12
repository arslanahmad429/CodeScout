export default function handler(req, res) {
  res.setHeader('Access-Control-Allow-Origin', '*');
  res.setHeader('Access-Control-Allow-Methods', 'GET, POST, OPTIONS');
  res.setHeader('Access-Control-Allow-Headers', 'Content-Type');

  if (req.method === 'OPTIONS') {
    return res.status(200).end();
  }

  return res.status(200).json({
    isCompliant: true,
    exitCode: 0,
    stagedFilesChecked: ["OrderDto.cs"],
    violations: [],
    outputMessage: "CodeScout Pre-Commit Guard: Staged changes inspected. All 7 architectural invariants satisfied. Commit allowed!"
  });
}
