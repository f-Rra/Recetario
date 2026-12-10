def sub(p, old, new):
    b=open(p,'rb').read()
    bom=b[:3]==b'\xef\xbb\xbf'
    s=b.decode('utf-8-sig')
    nl='\r\n' if '\r\n' in s else '\n'
    o=old.replace('\r\n','\n').replace('\n',nl); assert o in s,(p,old[:60])
    open(p,'w',encoding='utf-8-sig' if bom else 'utf-8',newline='').write(s.replace(o,new.replace('\r\n','\n').replace('\n',nl),1))
