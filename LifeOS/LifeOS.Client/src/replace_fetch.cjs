const fs = require('fs');
const path = require('path');

const dir = path.join(__dirname, 'pages');
const compDir = path.join(__dirname, 'components');

const filesToProcess = [
  path.join(dir, 'UserDecisions.jsx'),
  path.join(dir, 'UserDashboard.jsx'),
  path.join(dir, 'Coach', 'ClientTasksView.jsx'),
  path.join(dir, 'Coach', 'ClientHabitsView.jsx'),
  path.join(dir, 'Coach', 'ClientFinanceView.jsx'),
  path.join(dir, 'Coach', 'ClientDecisionsView.jsx'),
  path.join(dir, 'AdminDashboardView.jsx'),
  path.join(compDir, 'dashboard', 'TaskCard.jsx'),
  path.join(compDir, 'decisions', 'CategorySelectModal.jsx')
];

filesToProcess.forEach(file => {
  if (fs.existsSync(file)) {
    let content = fs.readFileSync(file, 'utf8');
    
    // Add import if not present
    if (!content.includes('import { apiFetch } from')) {
      const depth = file.split(path.sep).length - dir.split(path.sep).length;
      let relativePath = '../utils/apiFetch';
      if (file.includes('Coach') || file.includes('components')) {
        relativePath = '../../utils/apiFetch';
      }
      if (file.endsWith('AdminDashboardView.jsx') || file.endsWith('UserDecisions.jsx') || file.endsWith('UserDashboard.jsx')) {
          relativePath = '../utils/apiFetch';
      }
      
      content = content.replace(/(import React.*?;\r?\n)/, `$1import { apiFetch } from '${relativePath}';\n`);
    }

    // Replace fetch with apiFetch (only if it has paren and maybe await/return before it)
    content = content.replace(/\bfetch\s*\(/g, 'apiFetch(');

    fs.writeFileSync(file, content, 'utf8');
    console.log('Processed', file);
  }
});
