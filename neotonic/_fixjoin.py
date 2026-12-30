import re, io, os
# fix broken string.Join messages
fixes = [
 (r'Controllers\AnnualPlanController.cs', 
  'return BadRequest(new { message = $"Materials do not exist or are inactive: {string.Join(|?????? ??? ?????? ?? ??? ????: {string.Join(", ", invalidIds)}" });',
  'return BadRequest(new { message = $"Materials do not exist or are inactive: {string.Join(\", \", invalidIds)}|المواد غير موجودة أو غير نشطة: {string.Join(\", \", invalidIds)}" });'),
 (r'Controllers\MaintenanceSchedulesController.cs',
  'return BadRequest(new { message = $"Machines do not exist or are inactive: {string.Join(|?????? ??? ?????? ?? ??? ????: {string.Join(", ", invalid)}" });',
  'return BadRequest(new { message = $"Machines do not exist or are inactive: {string.Join(\", \", invalid)}|الآلات غير موجودة أو غير نشطة: {string.Join(\", \", invalid)}" });'),
]
for path, old, new in fixes:
    p = os.path.join(r'D:\projects\NeoTonicInv\neotonic', path)
    t = open(p, encoding='utf-8').read()
    if old not in t:
        print('NOT FOUND', path)
        # try to locate
        for i,line in enumerate(t.split('\n'),1):
            if 'string.Join(|' in line:
                print('  line',i,repr(line[:120]))
    else:
        open(p,'w',encoding='utf-8',newline='').write(t.replace(old,new))
        print('fixed', path)
