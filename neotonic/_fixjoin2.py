import re, os

def fix_file(path):
    t = open(path, encoding='utf-8').read()
    # pattern: $"Materials/Machines ... {string.Join(|ARABIC: {string.Join(", ", var)}"
    # broken form
    new = re.sub(
        r'return BadRequest\(new \{ message = \$"([^"]*?)\{string\.Join\(\|[^"]*?\{string\.Join\(", ", (\w+)\)\}" \}\);',
        lambda m: 'return BadRequest(new { message = $"' + m.group(1) + '{string.Join(\", \", ' + m.group(2) + ')}|' +
                  ('المواد غير موجودة أو غير نشطة: ' if 'Materials' in m.group(1) else 'الآلات غير موجودة أو غير نشطة: ') +
                  '{string.Join(\", \", ' + m.group(2) + ')}" });',
        t)
    if new != t:
        open(path,'w',encoding='utf-8',newline='').write(new)
        print('fixed', path)
    else:
        print('no change', path)

fix_file(r'D:\projects\NeoTonicInv\neotonic\Controllers\AnnualPlanController.cs')
fix_file(r'D:\projects\NeoTonicInv\neotonic\Controllers\MaintenanceSchedulesController.cs')
