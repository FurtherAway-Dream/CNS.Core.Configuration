const { execSync } = require('child_process');
const path = require('path');

const commands = [
  'dotnet restore CNS.Core.Configuration.sln',
  'dotnet build CNS.Core.Configuration.sln --no-restore',
  'dotnet test CNS.Core.Configuration.sln --no-build --verbosity normal'
];

let stepFailed = false;

for (let i = 0; i < commands.length; i++) {
  const stepNum = i + 1;
  console.log(`\n========== STEP ${stepNum} ==========`);
  console.log(`Command: ${commands[i]}\n`);
  
  try {
    const output = execSync(commands[i], {
      cwd: path.dirname(__filename),
      encoding: 'utf-8',
      maxBuffer: 50 * 1024 * 1024,
      stdio: 'pipe'
    });
    console.log(output);
  } catch (e) {
    console.error(`STEP ${stepNum} FAILED:\n`);
    console.error(e.stdout ? e.stdout.toString() : '');
    console.error(e.stderr ? e.stderr.toString() : '');
    console.error(e.message);
    stepFailed = true;
    
    if (stepNum === 2) {
      console.log('\n========== COMPILER ERRORS ==========');
      console.log(e.stdout ? e.stdout.toString() : '');
      process.exit(1);
    } else if (stepNum === 3) {
      console.log('\n========== TEST FAILURES ==========');
      console.log(e.stdout ? e.stdout.toString() : '');
      process.exit(1);
    }
  }
}

if (!stepFailed) {
  console.log('\n========== ALL STEPS COMPLETED SUCCESSFULLY ==========');
}
