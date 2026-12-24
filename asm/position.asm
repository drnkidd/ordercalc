; Windows x64, MASM. RCX = price (int64), EDX = quantity (int32).
.code
position PROC
    mov     rax, rcx
    movsxd  rdx, edx
    imul    rax, rdx
    ret
position ENDP
END
