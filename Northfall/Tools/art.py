import os,struct,math
base=os.path.abspath(os.path.join(os.path.dirname(__file__),'../Assets/Art'))+'/'
def write(name,parts,frames=(),boxes=()):
 with open(base+'Models/'+name+'.bytes','wb') as f:
  def pack(fmt,*v):f.write(struct.pack('<'+fmt,*v))
  pack('i',len(parts))
  for mat,(verts,indices) in parts.items():
   pack('B',len(mat));f.write(mat.encode())
   pack('ii',len(verts),len(indices))
   for v in verts:pack('8f',*v)
   pack(str(len(indices))+'i',*indices)
  pack('i',len(frames))
  for frame in frames:
   for v in frame:pack('6f',*v)
  pack('i',len(boxes))
  for box in boxes:pack('6f',*box)
 print('WROTE',name,sum(len(p[1])//3 for p in parts.values()),'tri',len(frames),'frames')
