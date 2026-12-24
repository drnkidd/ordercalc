 .text
.globl position
position:
#ifdef _WIN32
    movq %rcx, %rax
    movslq %edx, %rdx
    imulq %rdx, %rax
#else
    movq %rdi, %rax
    movslq %esi, %rsi
    imulq %rsi, %rax
#endif
    ret
