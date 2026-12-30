* Sigma Storm engine for the FM77AV, 320 x 200 with 4096 colors.
* Page 1 holds the background, scrolled by hardware one line at a time.
* Page 0 holds two layers of three planes: ships (XOR) and shots.
* MMR segment zero: slot 0 sees the sub I/O or an expansion bank,
* slots 8..D see the three planes of a layer. This file replaces av.asm.

* ---- Fixed RAM, all of it outside the VRAM window --------------------
b_max   equ 64
b_size  equ 12
bul     equ $e400       ; enemy shots: kind, spare, x, y, vx, vy, old address
bul_end equ bul+b_max*b_size
p_max   equ 24
pls     equ bul_end     ; the player's shots, the same record
pls_end equ pls+p_max*b_size
e_max   equ 28
e_size  equ 24
ent     equ pls_end     ; ship, big enemy, enemies, items, explosions
ent_end equ ent+e_max*e_size
evq     equ $eac0       ; sixteen events of four bytes
cells   equ $ec00       ; V@ and V!, 64 cells

* Shot record
b_kind  equ 0           ; 0 free, 1 red, 2 blue, 3 and 4 small. bit7 grazed
b_x     equ 2
b_y     equ 4
b_vx    equ 6
b_vy    equ 8
b_old   equ 10
* Entity record. x and y are pixels of the play area plus 32, 8.8.
e_type  equ 0
e_wait  equ 1
e_x     equ 2
e_y     equ 4
e_vx    equ 6
e_vy    equ 8
e_hp    equ 10
e_t     equ 12
e_a     equ 13
e_b     equ 14
e_c     equ 15
e_im    equ 16
e_oim   equ 17
e_ox    equ 18
e_oy    equ 19
e_imm   equ 20
e_fire  equ 21

* Forth's cells which the engine reads or writes (low byte is at +1)
v_dirx  equ cells+0
v_diry  equ cells+2
v_slow  equ cells+4
v_power equ cells+6
v_fire  equ cells+8
v_inv   equ cells+10
v_dead  equ cells+12
v_late  equ cells+14
v_graze equ cells+16
v_count equ cells+18

av_active equ $eb00
av_ready equ $eb01
av_count equ $eb02
av_mask equ $eb03
s_x     equ $eb04
s_y     equ $eb05
s_col   equ $eb06
s_src   equ $eb07
s_rows  equ $eb09
s_skip  equ $eb0a
s_dst   equ $eb0b
s_wide  equ $eb0d
s_h     equ $eb0e
s_n     equ $eb0f
s_strd  equ $eb10
g_ang   equ $eb12
g_spd   equ $eb13
g_kind  equ $eb14
g_dx    equ $eb15
g_dy    equ $eb16
g_vx    equ $eb17
g_vy    equ $eb19
g_next  equ $eb1b
p_next  equ $eb1d
g_n     equ $eb1f
g_step  equ $eb20
seed    equ $eb21
scr_row equ $eb23
scr_acc equ $eb25
scr_off equ $eb26
vb_was  equ $eb28
vb_cnt  equ $eb29
vb_tick equ $eb2a
vb_song equ $eb2b
mu_base equ $eb2c
mu_pos  equ $eb2e
mu_on   equ $eb2f
ev_in   equ $eb30
ev_out  equ $eb31
big_im  equ $eb32       ; 0 none, else address of the picture's table
big_ox  equ $eb34
big_oy  equ $eb35
big_was equ $eb36
big_dty equ $eb38
h_best  equ $eb39
lz_t    equ $eb3a
lz_x    equ $eb3b
lz_v    equ $eb3d
lz_top  equ $eb3f
lz_old  equ $eb40
lz_rows equ $eb42
fire_t  equ $eb43
hitw    equ $eb44
hith    equ $eb45
e_end   equ $eb46
cue_row equ $eb48
pal_f   equ $eb4b
pal_s   equ $eb4c
pal_rgb equ $eb4d
stars   equ $eb50       ; 16 of column, mask, y, speed
av_text equ $eb90
av_len  equ $eb92
av_col  equ $eb94
av_rowno equ $eb96
av_color equ $eb98
av_scale equ $eb9a
st_ox   equ $eb9c
i_ptr   equ $eb9e
g_div   equ $eba0
st_was  equ $eba2
fire_m  equ $eba1

* ---- Screen on and off -----------------------------------------------
av_on   tst av_active
        bne av_ret
av_wait tst $fd05
        bmi av_wait
        lda #$80
        sta $fd05
av_ack  tst $fd05
        bpl av_ack
        inc av_active
        lbsr av_mmr
        lda #$40
        sta $fd12
        lbsr st_palette
        lbra av_wipe
av_off  tst av_active
        beq av_ret
        clr av_active
        clr $fd93
        clr $fd12
        clr $fd05
        lbsr fm_screen_init
        lbsr snd_mute
av_ret  rts
av_mmr  clr $fd90
        ldx #$fd80
        lda #$30
av_bank sta ,x+
        inca
        cmpa #$40
        blo av_bank
        lda #$1d
        sta $fd80
        rts
* Black screen and empty tables.
av_wipe tst av_active
        beq av_ret
        pshs y
        lbsr av_map
        tst $0409
        tst $0408
        lda #$20
av_page sta $0430
        pshs a
        clr $040e
        clr $040f
        lda #$10
        bsr av_set
        bsr av_zero
        lda #$12
        bsr av_set
        bsr av_zero
        puls a
        tsta
        beq av_clean
        clra
        bra av_page
av_clean clr $fd93
        puls y
        lbra av_reset
av_zero ldx #$8000
        ldd #0
av_zloop std ,x++
        cmpx #$e000
        blo av_zloop
        rts
av_map  lda #$10
        bsr av_set
        lda #$80
        sta $fd93
        rts
av_set  ldx #$fd88
av_slot sta ,x+
        inca
        sta ,x+
        adda #3
        cmpx #$fd8e
        blo av_slot
        rts
av_reset ldx #bul
        ldd #0
av_initr std ,x++
        cmpx #$eb00
        blo av_initr
        std scr_row
        std scr_off
        std big_im
        std big_was
        std lz_old
        sta scr_acc
        sta lz_t
        sta ev_in
        sta ev_out
        sta mu_on
        ldd #bul
        std g_next
        ldd #pls
        std p_next
        lda #255
        sta big_ox
        ldd #$a55a
        std seed
        ldx #stars
        ldb #16
        stb s_n
av_seed lda #19
        lbsr rnd8
        adda #10
        sta ,x+
        lda #8
        lbsr rnd8
        pshs x
        ldx #av_masks
        lda a,x
        puls x
        sta ,x+
        lda #200
        lbsr rnd8
        sta ,x+
        lda s_n
        anda #1
        inca
        sta ,x+
        dec s_n
        bne av_seed
        rts
av_masks fcb 128,64,32,16,8,4,2,1
* A = limit, returns A = 0 .. limit-1. B is lost.
rnd8    pshs a
        ldd seed
        lsra
        rorb
        bcc rnd_no
        eora #$b4
rnd_no  std seed
        eorb seed
        puls a
        mul
        rts
st_rnd  lbsr popd
        tfr b,a
        bsr rnd8
        tfr a,b
        clra
        lbra pushd

* ---- Palette ---------------------------------------------------------
* A shot hides a ship and a ship hides the background.
st_palette clr pal_s
sp_s    clr pal_f
sp_f    clr av_count
sp_b    lda pal_s
        beq sp_ship
        ldx #pal_shot
        bra sp_pick
sp_ship lda pal_f
        beq sp_back
        ldx #pal_ship
        bra sp_pick
sp_back lda av_count
        ldx #pal_back
sp_pick ldb #3
        mul
        abx
        ldd ,x
        std pal_rgb
        lda 2,x
        sta pal_rgb+2
        ldx #ix_shot
        ldb pal_s
        aslb
        ldd b,x
        ldx #ix_ship
        pshs d
        ldb pal_f
        aslb
        ldd b,x
        addd ,s
        std ,s
        ldx #ix_back
        ldb av_count
        aslb
        ldd b,x
        addd ,s++
        std $fd30
        ldd pal_rgb         ; blue, red
        std $fd32
        lda pal_rgb+2       ; green
        sta $fd34
        inc av_count
        lda av_count
        cmpa #8
        blo sp_b
        inc pal_f
        lda pal_f
        cmpa #8
        blo sp_f
        inc pal_s
        lda pal_s
        cmpa #8
        blo sp_s
        rts
ix_back fdb 0,2,32,34,512,514,544,546
ix_ship fdb 0,8,128,136,2048,2056,2176,2184
ix_shot fdb 0,4,64,68,1024,1028,1088,1092
* Entries are blue, red, green. Colors of the C64.
pal_back fcb 0,0,0,7,7,7,10,0,0,3,3,3,6,6,2,15,15,15,0,0,0,0,0,0
pal_ship fcb 0,0,0,15,0,8,5,13,8,12,12,4,5,0,12,10,8,9,7,14,14,15,15,15
* 1 the player's shots, 2 red outer, 4 blue outer, both the bright core
pal_shot fcb 0,0,0,14,10,15,6,15,4,6,15,4,15,3,9,15,3,9,15,15,15,15,15,15

* ---- Loading the expansion -------------------------------------------
st_prep lbsr av_off
        pshs y
        clr av_ready
        clr $fd90
        ldx #$fd80
        lda #$30
av_lin  sta ,x+
        inca
        cmpa #$40
        blo av_lin
        ldd #1
        std $fd8a
        ldy #1024
        ldx #$a000
av_read pshs x
        tfr y,d
        ldx #$0500
        jsr $0303
        puls x
        bcs av_io
        lda #$80
        sta $fd93
        pshs y
        ldy #$0500
av_copy ldd ,y++
        std ,x++
        cmpy #$0600
        blo av_copy
        clr $fd93
        puls y
        leay 1,y
        cmpx #$b000
        blo sky_same
        inc $fd8a
        ldx #$a000
sky_same cmpy #1024+st_blocks
        blo av_read
        inc av_ready
        puls y,pc
av_io   puls y
        lbra syntax

* ---- The clock of the game and of the music --------------------------
* The vertical sync lasts half a millisecond and is easy to miss, so look
* for the whole blanking, 62 lines without display. The display bit is also
* low for 48 of the 127 cycles of a line: low twice, 60 cycles apart, is the
* blanking. Look at least every 7000 cycles. A timer of the sound card would
* be exact, but keeps the emulator from its fast sound rendering. Uses A.
vb_poll lda $fd12
        bita #2
        bne vb_show
        tst vb_was
        bne vb_same
        lda #9
vb_wait deca
        bne vb_wait
        lda $fd12
        bita #2
        bne vb_same
        inc vb_was
        inc vb_cnt
        rts
vb_show clr vb_was
vb_same rts
* One step is two fields. Count in V cell 7 the steps which came late.
st_sync bsr vb_poll
        lda vb_cnt
        suba vb_tick
        cmpa #2
        blo st_sync
        cmpa #3
        blo sy_ok
        ldx v_late
        leax 1,x
        stx v_late
sy_ok   lda vb_cnt
        sta vb_tick
* Fall through: a sixteenth of the tune is six fields.
mu_step tst mu_on
        beq mu_done
        lda vb_cnt
        suba vb_song
        cmpa #6
        blo mu_done
        lda vb_song
        adda #6
        sta vb_song
        lda mu_pos
        inca
        anda #127
        sta mu_pos
mu_row  ldb #3
        lda mu_pos
        mul
        addd mu_base
        tfr d,x
        lda #tune_bank
        sta $fd80
        lda #$80
        sta $fd93
        ldd ,x
        std cue_row
        lda 2,x
        sta cue_row+2
        clr $fd93
        lda #$1d
        sta $fd80
        clrb
cue_loop ldx #cue_row
        lda b,x
        cmpa #255
        beq cue_next
        sta snd_arg+1
        clr snd_arg
        clra
        std snd_ch
        pshs b
        lbsr snd_play
        puls b
cue_next incb
        cmpb #3
        blo cue_loop
* The drums are on the card's SSG: kick, hat, snare, hat in eighths.
        lda mu_pos
        lsra
        bcs mu_done
        anda #3
        ldb #5
        mul
        ldx #cue_kit
        abx
        lda #1
        ldb ,x+
        lbsr snd_reg
        lda #6
        ldb ,x+
        lbsr snd_reg
        inca
        ldb ,x+
        lbsr snd_reg
        lda #11
        ldb ,x+
        lbsr snd_reg
        inca
        ldb ,x
        lbsr snd_reg
        ldd #$0810
        lbsr snd_reg
        ldd #$0d00
        lbra snd_reg
mu_done rts
* The third byte is the mixer; its bit 7 keeps port B an output for STICK.
cue_kit fcb 3,0,$be,$90,1
        fcb 0,2,$b7,$60,0
        fcb 0,9,$b7,$20,1
        fcb 0,2,$b7,$60,0
* n TUNE: 0 stage, 1 title, 2 boss, 3 silence
st_tune lbsr popd
        cmpb #3
        bhs mu_stop
        lda #128
        mul
        pshs d
        aslb
        rola
        addd ,s++
        addd #tune_at
        std mu_base
        clr mu_pos
        lda vb_cnt
        sta vb_song
        lda #1
        sta mu_on
        lbra mu_row
mu_stop clr mu_on
        ldb #2
mu_off  pshs b
        lda #$28
        lbsr snd_reg
        puls b
        decb
        bpl mu_off
        rts

* STICK -> buttons which went down since the last call: 16 or 32.
* The joystick is on connector 1 of the sound card: up, down, left, right
* and two buttons in bits 0 to 5 of port A, low when pressed. A change of
* direction moves or stops the ship, so the keys work while it is at rest.
* Button 2 is held for slow flight.
st_stick ldd #$0f2f
        lbsr snd_reg
        lda #14
        lbsr snd_select
        lda #9
        sta $fd15
        ldb $fd16
        clr $fd15
        comb
        andb #63
        stb s_n
        eorb st_was
        lda s_n
        sta st_was
        bitb #15
        beq sk_slow
        ldx #0
        bita #4
        beq sk_right
        ldx #-1
sk_right bita #8
        beq sk_setx
        ldx #1
sk_setx stx v_dirx
        ldx #0
        bita #1
        beq sk_down
        ldx #-1
sk_down bita #2
        beq sk_sety
        ldx #1
sk_sety stx v_diry
sk_slow bitb #32
        beq sk_new
        ldx #0
        bita #32
        beq sk_sets
        ldx #1
sk_sets stx v_slow
sk_new  andb s_n
        andb #48
        clra
        lbra pushd

* ---- Angles ----------------------------------------------------------
* g_ang and g_spd (quarters of 1/256 pixel a step) to g_vx and g_vy.
polar   lda g_ang
        adda #64
        bsr pl_axis
        std g_vx
        lda g_ang
        bsr pl_axis
        std g_vy
        rts
pl_axis pshs x
        ldx #st_sin
        tfr a,b
        abx
        lda ,x
        puls x
        tsta
        bmi pl_neg
        ldb g_spd
        mul
pl_div  lsra
        rorb
        lsra
        rorb
        lsra
        rorb
        lsra
        rorb
        lsra
        rorb
        rts
pl_neg  nega
        ldb g_spd
        mul
        bsr pl_div
        coma
        comb
        addd #1
        rts
* Angle of the player from A = x, B = y (both biased). Returns A.
aim     pshs d,x
        lda ent+e_x
        suba ,s
        bcc am_xp
        nega
        ldb #1
        bra am_x
am_xp   clrb
am_x    lsra                    ; halves keep the products in a byte
        sta g_dx
        lda ent+e_y
        suba 1,s
        bcc am_yp
        nega
        orb #2
am_yp   lsra
        sta g_dy
        pshs b
        cmpa g_dx
        bhi am_steep
        lda g_dy
        ldb g_dx
        bsr am_ratio
        bra am_quad
am_steep lda g_dx
        ldb g_dy
        bsr am_ratio
        nega
        adda #64
am_quad puls b                  ; first quadrant angle in A, signs in B
        lsrb
        bcc am_right
        nega
        adda #128
am_right lsrb
        bcc am_end
        nega
am_end  sta ,s
        puls d,x,pc
* A / B (A <= B) through 32 steps of arc tangent.
am_ratio tstb
        beq am_zero
        pshs b
        ldb #32
        mul
        clr g_div
am_div  subb ,s
        sbca #0
        bcs am_got
        inc g_div
        bra am_div
am_got  leas 1,s
        ldb g_div
        ldx #st_atan
        abx
        lda ,x
        rts
am_zero clra
        rts

* ---- Shooting --------------------------------------------------------
* A shot from A = x, B = y with g_ang, g_spd, g_kind. Keeps X.
fire    pshs a,x
        lbsr vb_poll
        lda ,s+
        cmpa #35
        blo fi_no
        cmpa #181
        bhi fi_no
        cmpb #34
        blo fi_no
        cmpb #228
        bhi fi_no
        pshs d
        ldx g_next
        ldb #b_max
fi_scan leax b_size,x
        cmpx #bul_end
        blo fi_try
        ldx #bul
fi_try  tst ,x
        beq fi_free
        decb
        bne fi_scan
        puls d
fi_no   puls x,pc
fi_free stx g_next
        lbsr polar
        puls d
        sta b_x,x
        stb b_y,x
        clr b_x+1,x
        clr b_y+1,x
        ldd g_vx
        std b_vx,x
        ldd g_vy
        std b_vy,x
        lda g_kind
        sta ,x
        puls x,pc
* g_n shots, g_step apart, around g_ang.
fan     pshs d
        lda g_n
        deca
        ldb g_step
        mul
        lsrb
        negb
        addb g_ang
        stb g_ang
fa_next ldd ,s
        bsr fire
        lda g_ang
        adda g_step
        sta g_ang
        dec g_n
        bne fa_next
        puls d,pc
* x y speed angle kind n step FAN. x and y are pixels of the play area.
st_fan  lbsr popd
        stb g_step
        lbsr popd
        stb g_n
        lbsr popd
        stb g_kind
        lbsr popd
        stb g_ang
        lbsr popd
        lsra
        rorb
        lsra
        rorb
        stb g_spd
        bsr st_xy
        tst g_n
        bne fan
        rts
st_xy   lbsr popd
        addb #32
        pshs b
        lbsr popd
        addb #32
        tfr b,a
        puls b,pc
* x y AIM -> angle
st_aim  bsr st_xy
        lbsr aim
        tfr a,b
        clra
        lbra pushd
* Remove every enemy shot. Their pictures go with the next step.
st_calm ldx #bul
ca_next clr ,x
        leax b_size,x
        cmpx #bul_end
        blo ca_next
        clr lz_t
        rts
* x y dx LASER: a beam from y down, after a warning
st_laser lbsr popd
        std lz_v
        bsr st_xy
        tst lz_t
        bne la_ret
        sta lz_x
        clr lz_x+1
        subb #32
        stb lz_top
        lda #1
        sta lz_t
la_ret  rts

* ---- Entities --------------------------------------------------------
* hit points, half width, half height, first picture
types   fdb 0
        fcb 0,0,0
        fdb 1
        fcb 5,5,im_weave
        fdb 1
        fcb 4,5,im_dart
        fdb 1
        fcb 5,5,im_swoop
        fdb 1
        fcb 4,4,im_hunt
        fdb 18
        fcb 9,10,im_gun
        fdb 12
        fcb 8,8,im_spin
        fdb 3
        fcb 4,5,im_mine
        fdb 70
        fcb 6,5,im_canon
        fdb 0
        fcb 0,0,im_blast
        fdb 0
        fcb 0,0,im_boom
        fdb 0
        fcb 9,9,im_gem
        fdb 0
        fcb 9,9,im_capp
        fdb 0
        fcb 9,9,im_capb
        fdb 750
        fcb 18,19,0
        fdb 150
        fcb 14,16,0
t_canon equ 8
t_blast equ 9
t_boom  equ 10
t_gem   equ 11
t_boss  equ 14
t_carry equ 15
* x y type delay SPAWN -> slot, or -1 when the table is full
st_spawn lbsr popd
        stb s_n
        lbsr popd
        stb s_h
        lbsr st_xy
        bsr spawn
        bcs sw_full
        tfr x,d
        subd #ent
        ldx #0
sw_slot subd #e_size
        blo sw_done
        leax 1,x
        bra sw_slot
sw_done tfr x,d
        lbra pushd
sw_full ldd #-1
        lbra pushd
* A = x, B = y, s_h = type, s_n = delay. X = record, carry set when full.
spawn   pshs d
        lda s_h
        cmpa #t_boss
        blo sp_scan0
        ldx #ent+e_size
        bra sp_free
sp_scan0 ldx #ent+2*e_size
sp_scan tst ,x
        beq sp_free
        leax e_size,x
        cmpx #ent_end
        blo sp_scan
        puls d
        orcc #1
        rts
sp_free lda s_h
        sta ,x
        lda s_n
        sta e_wait,x
        puls d
        sta e_x,x
        stb e_y,x
        clr e_x+1,x
        clr e_y+1,x
        ldd #0
        std e_vx,x
        std e_vy,x
        std e_t,x               ; and e_a
        std e_b,x               ; and e_c
        std e_imm,x             ; and e_fire
        pshs y
        lda s_h
        ldb #5
        mul
        ldy #types
        leay d,y
        ldd ,y
        std e_hp,x
        lda 4,y
        sta e_im,x
        lda s_h
        cmpa #t_boss
        blo sp_small
        ldy #st_boss
        cmpa #t_boss
        beq sp_big
        ldy #st_carrier
sp_big  sty big_im
        inc big_dty
        lda #1
        sta e_imm,x
sp_small puls y
        andcc #$fe
        rts
* slot field E@ and value slot field E!: one byte of a record
st_rec  lbsr vb_poll
        lbsr popd
        pshs b
        lbsr popd
        cmpd #e_max
        lbhs rangeerr
        lda #e_size
        mul
        addd #ent
        tfr d,x
        puls b
        abx
        rts
st_get  bsr st_rec
        ldb ,x
        clra
        lbra pushd
st_put  bsr st_rec
        lbsr popd
        stb ,x
        rts
st_putw bsr st_rec
        lbsr popd
        std ,x
        rts
st_getw bsr st_rec
        ldd ,x
        lbra pushd
* EVENT -> x y type, or 0. Types: 1..15 killed, 64+ taken, 128 ship hit.
st_event lda ev_out
        cmpa ev_in
        beq ev_none
        ldb #4
        mul
        ldx #evq
        abx
        lda ev_out
        inca
        anda #15
        sta ev_out
        ldb 1,x
        bsr ev_push
        ldb 2,x
        bsr ev_push
        ldb ,x
        clra
        lbra pushd
ev_push clra
        subb #32
        sbca #0
        pshs x
        lbsr pushd
        puls x,pc
ev_none ldd #0
        lbra pushd
* Queue type A at the place of record X.
event   pshs d,y
        lda ev_in
        ldb #4
        mul
        ldy #evq
        leay b,y
        lda ,s
        sta ,y
        lda e_x,x
        sta 1,y
        lda e_y,x
        sta 2,y
        lda ev_in
        inca
        anda #15
        cmpa ev_out
        beq ev_lost
        sta ev_in
ev_lost puls d,y,pc

* ---- One step of the game --------------------------------------------
st_step tst av_active
        lbeq la_ret
        tst av_ready
        lbeq la_ret
        pshs y,u
        lbsr ship_go
        lbsr ent_go
        lbsr pls_go
        lbsr bul_go
        lbsr vb_poll
        lbsr hits
        lbsr vb_poll
        lbsr lz_go
        lbsr av_map
        lbsr scroll
        lbsr ent_draw
        lda #$1d
        sta $fd80
        lda #$12
        lbsr av_set
        lbsr star_go
        lbsr pls_draw
        lbsr lz_draw
        lbsr bul_draw
        clr $fd93
        puls y,u,pc

* The background moves down 0.54 pixels a step.
scroll  lda scr_acc
        adda #138
        sta scr_acc
        lbcc la_ret
scr_line lda #$24
        sta $0430
        ldd scr_off
        subd #40
        anda #$1f
        std scr_off
        std $040e
        ldd scr_row
        subd #1
        anda #1
        std scr_row
        bsr scr_copy
        lda #$1d
        sta $fd80
        clr $0430
        rts
* Row scr_row of the strip to the top line. Bank = row / 64.
scr_copy ldd scr_row
        pshs b
        aslb
        rola
        aslb
        rola
        sta $fd80
        puls a
        anda #63
        ldb #64
        mul
        tfr d,x
        ldy #$800a
        bsr scr_part
        ldy #$a00a
        bsr scr_part
        ldy #$c00a
scr_part ldd ,x
        std ,y
        ldd 2,x
        std 2,y
        ldd 4,x
        std 4,y
        ldd 6,x
        std 6,y
        ldd 8,x
        std 8,y
        ldd 10,x
        std 10,y
        ldd 12,x
        std 12,y
        ldd 14,x
        std 14,y
        ldd 16,x
        std 16,y
        lda 18,x
        sta 18,y
        leax 19,x
* The panels: what left at the bottom comes round again up here.
        ldd #0
        std -10,y
        std -8,y
        std -6,y
        std -4,y
        std -2,y
        std 19,y
        std 21,y
        std 23,y
        std 25,y
        std 27,y
        sta 29,y
        rts
* SKY fills the play area with the background.
st_sky  tst av_active
        lbeq la_ret
        tst av_ready
        lbeq la_ret
        pshs y,u
        lbsr av_map
        lda #200
        sta s_rows
sk_line bsr scr_line
        dec s_rows
        bne sk_line
        clr $fd93
        puls y,u,pc

* The ship is record 0. Speeds are 3.86 and 1.90 pixels a step.
ship_go ldx #ent
        lda #im_ship
        ldb v_dirx+1
        beq sh_im
        inca
sh_im   sta e_im,x
        ldd v_dead
        bne sh_hide
        ldd v_inv
        beq sh_seen
        subd #1
        std v_inv
        bitb #2
        beq sh_seen
sh_hide clr e_im,x
sh_seen ldd v_dead
        bne sh_ret
        ldd #987
        tst v_slow+1
        beq sh_fast
        ldd #487
sh_fast std g_vx
        lda v_dirx+1
        beq sh_line
        lda v_diry+1
        beq sh_line
        ldd g_vx
        lsra
        rorb
        lsra
        rorb
        pshs d
        ldd g_vx
        subd ,s++
        std g_vx
sh_line ldd e_x,x
        tst v_dirx+1
        beq sh_xok
        bmi sh_left
        addd g_vx
        bra sh_xok
sh_left subd g_vx
sh_xok  cmpa #38
        bhs sh_x1
        lda #38
sh_x1   cmpa #178
        bls sh_x2
        lda #178
sh_x2   std e_x,x
        ldd e_y,x
        tst v_diry+1
        beq sh_yok
        bmi sh_up
        addd g_vx
        bcc sh_yok
        lda #225
        bra sh_yok
sh_up   subd g_vx
sh_yok  cmpa #40
        bhs sh_y1
        lda #40
sh_y1   cmpa #225
        bls sh_y2
        lda #225
sh_y2   std e_y,x
* A volley every three steps.
        inc fire_t
        lda fire_t
        cmpa #3
        blo sh_ret
        clr fire_t
        tst v_fire+1
        beq sh_ret
        lda v_power+1
        ldb #1
        cmpa #2
        blo sh_one
        incb
sh_one  stb g_kind
        ldd #0
        std g_vx
        ldd #-3250
        std g_vy
        bsr shot
        lda v_power+1
        cmpa #3
        blo sh_sfx
        lda #3
        sta g_kind
        ldd #-3000
        std g_vy
        ldd #620
        std g_vx
        bsr shot
        ldd #-620
        std g_vx
        bsr shot
        lda v_power+1
        cmpa #5
        blo sh_sfx
        inc fire_m
        lda fire_m
        anda #3
        bne sh_sfx
        lda #4
        sta g_kind
        ldd #-1100
        std g_vy
        ldd #500
        std g_vx
        bsr shot
        ldd #-500
        std g_vx
        bsr shot
sh_sfx  equ *
sh_ret  rts
* One of the player's shots from the ship X.
shot    pshs x
        ldx p_next
        leax b_size,x
        cmpx #pls_end
        blo st_put1
        ldx #pls
st_put1 stx p_next
        tst ,x
        bne st_busy
        lda g_kind
        sta ,x
        lda ent+e_x
        clrb
        std b_x,x
        lda ent+e_y
        suba #10
        std b_y,x
        ldd g_vx
        std b_vx,x
        ldd g_vy
        std b_vy,x
st_busy puls x,pc
pls_go  ldx #pls
pg_next lda ,x
        beq pg_skip
        cmpa #4
        bne pg_move
        bsr homing
pg_move ldd b_x,x
        addd b_vx,x
        std b_x,x
        cmpa #40
        blo pg_kill
        cmpa #176
        bhi pg_kill
        ldd b_y,x
        addd b_vy,x
        std b_y,x
        cmpa #38
        blo pg_kill
        cmpa #222
        bls pg_skip
pg_kill clr ,x
pg_skip leax b_size,x
        cmpx #pls_end
        blo pg_next
        rts
* A missile steers toward the first enemy which is above it.
homing  ldy #ent+e_size
ho_next lda ,y
        beq ho_skip
        cmpa #t_blast
        blo ho_can
        cmpa #t_boss
        blo ho_skip
ho_can  tst e_wait,y
        bne ho_skip
        tst e_imm,y
        bne ho_skip
        lda e_y,y
        cmpa b_y,x
        bhs ho_skip
        ldd b_vx,x
        pshs a
        lda e_x,y
        cmpa b_x,x
        puls a
        blo ho_left
        addd #90
        bra ho_set
ho_left subd #90
ho_set  std b_vx,x
        ldd b_vy,x
        subd #60
        cmpa #-10
        blt ho_end
        std b_vy,x
ho_end  rts
ho_skip leay e_size,y
        cmpy #ent_end
        blo ho_next
        rts

* Enemy shots: move, and compare with the ship.
bul_go  ldx #bul
        lda ent+e_x
        suba #9
        sta g_dx
        lda ent+e_y
        suba #9
        sta g_dy
        clr s_n
bg_next lda ,x
        beq bg_skip
        inc s_n
        ldd b_x,x
        addd b_vx,x
        std b_x,x
        suba #34
        cmpa #147
        bhi bg_kill
        ldd b_y,x
        addd b_vy,x
        std b_y,x
        suba #34
        cmpa #195
        bhi bg_kill
        lda b_x,x
        suba g_dx
        cmpa #18
        bhi bg_skip
        ldb b_y,x
        subb g_dy
        cmpb #18
        bhi bg_skip
        cmpa #7
        blo bg_near
        cmpa #11
        bhi bg_near
        cmpb #7
        blo bg_near
        cmpb #11
        bhi bg_near
        lbsr ship_hit
        bra bg_skip
bg_near lda ,x
        bmi bg_skip
        ora #$80
        sta ,x
        ldd v_graze
        addd #1
        std v_graze
bg_skip leax b_size,x
        cmpx #bul_end
        blo bg_next
        ldb s_n
        clra
        std v_count
        rts
bg_kill clr ,x
        bra bg_skip
ship_hit ldd v_inv
        bne sh_safe
        ldd v_dead
        bne sh_safe
        lda #45
        sta v_dead+1
        pshs x
        ldx #ent
        lda #128
        lbsr event
        puls x
sh_safe rts

* The player's shots against the enemies, and both against the ship.
hits    ldy #ent+e_size
hi_ent  lda ,y
        lbeq hi_next
        tst e_wait,y
        lbne hi_next
        ldb #5
        mul
        ldx #types
        abx
        ldd 2,x
        sta hitw
        stb hith
        lda e_x,y
        suba ent+e_x
        bcc hi_1
        nega
hi_1    cmpa hitw
        bhi hi_far
        lda e_y,y
        suba ent+e_y
        bcc hi_2
        nega
hi_2    cmpa hith
        bhi hi_far
        lda ,y
        cmpa #t_blast
        blo hi_ram
        cmpa #t_boss
        bhs hi_ram
        cmpa #t_gem
        blo hi_next
        ldb v_dead+1
        bne hi_next
        adda #64
        tfr y,x
        lbsr event
        clr ,y
        bra hi_next
hi_ram  lbsr ship_hit
hi_far  lda ,y
        cmpa #t_blast
        blo hi_shoot
        cmpa #t_boss
        blo hi_next
hi_shoot tst e_imm,y
        bne hi_next
        lda hitw
        adda #4
        sta hitw
        lda hith
        adda #7
        sta hith
        lda e_y,y
        cmpa #30
        blo hi_next
        ldx #pls
hi_pls  ldb ,x
        beq hi_miss
        lda b_x,x
        suba e_x,y
        bcc hi_3
        nega
hi_3    cmpa hitw
        bhi hi_miss
        lda b_y,x
        suba e_y,y
        bcc hi_4
        nega
hi_4    cmpa hith
        bhi hi_miss
        clr ,x
        ldx #damage
        abx
        ldb ,x
        bsr harm
        bra hi_next
hi_miss leax b_size,x
        cmpx #pls_end
        blo hi_pls
hi_next leay e_size,y
        cmpy #ent_end
        lblo hi_ent
        rts
* One volley stands for one and a half of the original's.
damage  fcb 0,2,5,2,6
* B points off record Y. A dead enemy becomes an explosion.
harm    pshs b
        ldd e_hp,y
        subb ,s
        sbca #0
        leas 1,s
        std e_hp,y
        bgt ha_live
        tfr y,x
        lda ,y
        lbsr event
        ldb #t_blast
        cmpa #5
        blo ha_set
        incb
ha_set  cmpa #t_boss
        blo ha_small
        pshs d
        ldd #0
        std big_im
        inc big_dty
        puls d
ha_small stb ,y
        clr e_t,y
        ldd #0
        std e_vx,y
        ldd #60
        std e_vy,y
ha_live rts
* n HARM: a bomb, every enemy on the screen loses n points
st_harm lbsr popd
        stb g_step
        pshs y
        ldy #ent+e_size
bo_next lda ,y
        beq bo_skip
        cmpa #t_blast
        blo bo_can
        cmpa #t_boss
        blo bo_skip
bo_can  tst e_wait,y
        bne bo_skip
        tst e_imm,y
        bne bo_skip
        lda e_y,y
        cmpa #26
        blo bo_skip
        ldb g_step
        bsr harm
bo_skip leay e_size,y
        cmpy #ent_end
        blo bo_next
        puls y,pc
* CROWD -> number of enemies alive or waiting
st_crowd clrb
        ldx #ent+e_size
cr_next lda ,x
        beq cr_skip
        cmpa #t_blast
        blo cr_one
        cmpa #t_boss
        blo cr_skip
cr_one  incb
cr_skip leax e_size,x
        cmpx #ent_end
        blo cr_next
        clra
        lbra pushd

* ---- Enemies ---------------------------------------------------------
* Speeds are the original's times 1.25: pixels for its units, two of its
* steps in one. X is the record. e_fire counts the steps to the next shot.
ent_go  ldx #ent+e_size
eg_next lda ,x
        beq eg_skip
        tst e_wait,x
        beq eg_live
        dec e_wait,x
        bra eg_skip
eg_live inc e_t,x
        asla
        pshs x
        ldx #ai
        ldd a,x
        std i_ptr
        puls x
        jsr [i_ptr]
        tst ,x
        beq eg_skip
        ldd e_x,x
        addd e_vx,x
        std e_x,x
        ldd e_y,x
        addd e_vy,x
        std e_y,x
        lda ,x
        cmpa #t_boss
        bhs eg_skip
        lda e_x,x
        cmpa #8
        blo eg_gone
        cmpa #210
        bhi eg_gone
        lda e_y,x
        cmpa #6
        blo eg_gone
        cmpa #250
        blo eg_skip
eg_gone clr ,x
eg_skip leax e_size,x
        cmpx #ent_end
        blo eg_next
        lbra vb_poll
ai      fdb ai_none,ai_weave,ai_dart,ai_swoop,ai_hunt,ai_gun,ai_spin,ai_mine
        fdb ai_canon,ai_blast,ai_boom,ai_item,ai_item,ai_item,ai_boss,ai_carry
ai_none rts
* Is the enemy where it may shoot? Carry clear when it is.
vis     lda e_y,x
        cmpa #36
        blo vi_no
        cmpa #200
        bhi vi_no
        lda e_x,x
        cmpa #34
        blo vi_no
        cmpa #180
        bhi vi_no
        andcc #$fe
        rts
vi_no   orcc #1
        rts
* One shot at the player: A = speed / 4, B = kind.
at_ship std g_spd
        bsr vis
        bcs ai_none
        ldd e_x,x
        ldb e_y,x
        pshs d
        lbsr aim
        sta g_ang
        puls d
        lbra fire
* Weave: x = center + 27 sin. The center is in e_a.
ai_weave tst e_a,x
        bne we_go
        lda e_x,x
        sta e_a,x
        lda #40
        lbsr rnd8
        inca
        sta e_fire,x
we_go   ldd #375
        std e_vy,x
        ldb e_t,x
        lda #6
        mul
        lda #27
        bsr wave
        adda e_a,x
        sta e_x,x
        dec e_fire,x
        bne ai_none
        lda #40
        sta e_fire,x
        ldd #103*256+1
        bra at_ship
* A * sin(B) / 128, signed, in A.
wave    pshs x
        ldx #st_sin
        abx
        ldb ,x
        puls x
        bmi wa_neg
        mul
        aslb
        rola
        rts
wa_neg  negb
        mul
        aslb
        rola
        nega
        rts
ai_dart lda e_t,x
        cmpa #20
        bhs da_slow
        ldd #950
        std e_vy,x
        rts
da_slow cmpa #38
        bhs da_dive
        cmpa #30
        bne da_brake
        ldd #143*256+1
        bsr at_ship
da_brake ldd e_vy,x
        lsra
        rorb
        lsra
        rorb
        pshs d
        ldd e_vy,x
        subd ,s++
        std e_vy,x
        rts
da_dive ldd e_vy,x
        cmpd #900
        bhi da_side
        addd #45
        std e_vy,x
da_side lda e_t,x
        cmpa #38
        bne da_ret
        lda #255
        lbsr rnd8
        tfr a,b
        clra
        subd #128
        aslb
        rola
        std e_vx,x
da_ret  rts
* Swoop: e_a is the angle, e_b its fraction, e_c the turn.
ai_swoop lda e_t,x
        cmpa #28
        beq so_fire
        cmpa #48
        bne so_turn
so_fire ldd #150*256+4
        lbsr at_ship
so_turn ldb e_c,x
        sex
        aslb
        rola
        addd e_a,x
        std e_a,x
        lda #187
        ldb #im_swoop
turned  sta g_spd
        pshs b
        lda e_a,x
        sta g_ang
        lbsr polar
        ldd g_vx
        std e_vx,x
        ldd g_vy
        std e_vy,x
        lda e_a,x
        suba #48
        lsra
        lsra
        lsra
        lsra
        lsra
        adda ,s+
        sta e_im,x
        rts
* Hunter: turns toward the ship, at most 4/256 of a turn a step.
ai_hunt lda e_t,x
        cmpa #1
        bne hu_go
        lda #64
        sta e_a,x
hu_go   cmpa #130
        bhs hu_fly
        lda e_x,x
        ldb e_y,x
        lbsr aim
        suba e_a,x
        cmpa #4
        ble hu_low
        lda #4
hu_low  cmpa #-4
        bge hu_turn
        lda #-4
hu_turn adda e_a,x
        sta e_a,x
        bra hu_not
hu_fly  lda #200
        sta e_t,x
hu_not  lda #156
        ldb #im_hunt
        bra turned
* Gun ship: down to a height, four fans of five, and away.
ai_gun  tst e_b,x
        bne gu_stay
        tst e_a,x
        bne gu_down
        lda #31
        lbsr rnd8
        adda #57
        sta e_a,x
gu_down ldd #450
        std e_vy,x
        lda e_y,x
        cmpa e_a,x
        blo gu_ret
        ldd #0
        std e_vy,x
        inc e_b,x
        lda #15
        sta e_fire,x
        rts
gu_stay lda e_c,x
        cmpa #4
        bhs gu_leave
        dec e_fire,x
        bne gu_ret
        lda #35
        sta e_fire,x
        inc e_c,x
        ldd #5*256+10
        std g_n
        ldd #119*256+3
fan_at  std g_spd
        lda e_x,x
        ldb e_y,x
        pshs d
        lbsr aim
        sta g_ang
        puls d
        lbra fan
gu_leave ldd #425
        std e_vy,x
gu_ret  rts
* Spinner: four shots which turn.
ai_spin ldd #212
        std e_vy,x
        lda e_t,x
        lsra
        anda #3
        adda #im_spin
        sta e_im,x
        lda e_t,x
        anda #7
        bne gu_ret
        lbsr vis
        bcs gu_ret
        ldd #4*256+64
        std g_n
        ldd #94*256+3
        std g_spd
        lda e_t,x
        ldb #10
        mul
        stb g_ang
        lda e_x,x
        ldb e_y,x
        lbra fan
ai_mine ldd #275
        std e_vy,x
        rts
* Cannons stay at e_a, e_b from the boss.
ai_canon lda ent+e_size
        cmpa #t_boss
        beq cn_live
        lda #t_blast
        sta ,x
        clr e_t,x
        rts
cn_live lda ent+e_size+e_x
        adda e_a,x
        sta e_x,x
        lda ent+e_size+e_y
        adda e_b,x
        sta e_y,x
        lda ent+e_size+e_imm
        sta e_imm,x
        bne gu_ret
        lda e_t,x
        adda e_c,x
        cmpa #38
        blo gu_ret
        clr e_t,x
        clr e_c,x
        ldd #119*256+1
        lbra at_ship
ai_blast lda e_t,x
        lsra
        lsra
        cmpa #3
        bhs bl_end
        adda #im_blast
        sta e_im,x
        rts
bl_end  clr ,x
        rts
ai_boom lda e_t,x
        lsra
        lsra
        cmpa #4
        bhs bl_end
        adda #im_boom
        sta e_im,x
        rts
ai_item ldd #300
        std e_vy,x
        rts
* Big enemies come down to the height e_a and sway e_b pixels.
ai_boss lda #32
        sta e_b,x
        lda #72
        bra big_go
ai_carry lda #17
        sta e_b,x
        lda #72
        tst e_c,x
        beq big_go
        lda #255
big_go  sta e_a,x
        tst e_imm,x
        beq bi_stay
        ldd #400
        std e_vy,x
        lda e_y,x
        cmpa e_a,x
        blo gu_ret
        clr e_imm,x
        clr e_t,x
        ldd #0
        std e_vy,x
bi_stay ldb e_t,x
        aslb
        lda e_b,x
        lbsr wave
        adda #108
        sta e_x,x
        lda e_a,x
        cmpa #255
        bne bi_ret
        ldd #375
        std e_vy,x
        lda e_y,x
        cmpa #245
        blo bi_ret
        clr ,x
        ldd #0
        std big_im
        inc big_dty
bi_ret  rts

* ---- Drawing the ships -----------------------------------------------
* The big enemy is an opaque rectangle. Take the others off before it is
* copied, and put them back afterwards.
ent_draw lda ent+e_size+e_x
        eora big_ox
        anda #$fe
        ora big_dty
        bne ed_big
        lda ent+e_size+e_y
        cmpa big_oy
        beq ed_plain
ed_big  ldx big_im
        bne ed_strip
        ldx big_was
        beq ed_plain
ed_strip ldy #ent
ed_off  lda big_oy              ; the others stay when they are far from it
        ldx big_im
        beq ed_gap
        lda ent+e_size+e_y
ed_gap  suba e_oy,y
        bcc ed_abs
        nega
ed_abs  cmpa #48
        bhi ed_far
        bsr ed_erase
        clr e_oim,y
        lbsr vb_poll
ed_far  leay e_size,y
        cmpy #ent_end
        blo ed_off
        lbsr big_draw
ed_plain ldy #ent
ed_next cmpy #ent+e_size
        beq ed_skip
        clrb
        lda ,y
        beq ed_none
        tst e_wait,y
        bne ed_none
        ldb e_im,y
ed_none cmpy #ent
        bne ed_same
        ldb e_im,y
ed_same cmpb e_oim,y
        bne ed_move
        tstb
        beq ed_skip
        lda e_x,y
        cmpa e_ox,y
        bne ed_move
        lda e_y,y
        cmpa e_oy,y
        beq ed_skip
ed_move pshs b
        bsr ed_erase
        puls b
        stb e_oim,y
        beq ed_skip
        lda e_x,y
        sta e_ox,y
        lda e_y,y
        sta e_oy,y
        bsr ed_erase
        lbsr vb_poll
ed_skip leay e_size,y
        cmpy #ent_end
        blo ed_next
        rts
ed_erase ldb e_oim,y
        lbeq bi_ret
        lda e_ox,y
        sta s_x
        lda e_oy,y
        sta s_y
* XOR picture B (from 1) at s_x, s_y. Keeps Y.
sprite  decb
        lda #8
        mul
        ldx #st_dir
        leax d,x
        lda ,x
        sta $fd80
        ldb s_x
        clra
        addb 5,x
        adca #0
        pshs b
        lsra
        rorb
        lsrb
        lsrb
        stb s_col
        puls a
        anda #6
        lsra
        ldb 7,x
        mul
        addd 1,x
        std s_src
        ldd 3,x
        sta s_wide
        stb s_h
        lda #3
        mul
        stb s_strd+1
        clr s_strd
        clr s_skip
        ldb 6,x
        sex
        addb s_y
        adca #0
        tsta
        bmi sr_above
        cmpb #200
        bhs sr_ret
        stb s_rows              ; top row for now
        lda #200
        suba s_rows
        cmpa s_h
        bls sr_cut
        lda s_h
sr_cut  exg a,b
        stb s_rows
        bra sr_place
sr_above negb
        cmpb s_h
        bhs sr_ret
        lda #3
        pshs b
        mul
        addd s_src
        std s_src
        ldb s_h
        subb ,s+
        stb s_rows
        clra
sr_place ldb #40
        mul
        addb s_col
        adca #$80
        std s_dst
sr_col  lda s_col
        suba #10
        cmpa #19
        bhs sr_out
        ldx s_src
        ldu s_dst
        lda s_rows
        sta s_n
sr_row  ldd ,x++
        eora ,u
        sta ,u
        eorb $2000,u
        stb $2000,u
        lda ,x+
        eora $4000,u
        sta $4000,u
        leau 40,u
        dec s_n
        bne sr_row
sr_out  inc s_col
        ldd s_src
        addd s_strd
        std s_src
        ldd s_dst
        addd #1
        std s_dst
        dec s_wide
        bne sr_col
sr_ret  rts

big_draw clr big_dty
        ldx big_im
        bne bd_new
* It is gone: blank the place where it was.
        ldx big_was
        stx big_im
        bsr bd_place
        lda #1
        sta av_mask
        bsr bd_copy
        ldd #0
        std big_im
        std big_was
        lda #255
        sta big_ox
        rts
bd_new  stx big_was
        lda ent+e_size+e_x
        sta big_ox
        lda ent+e_size+e_y
        sta big_oy
        bsr bd_place
        clr av_mask
        bra bd_copy
* X = picture's table. Sets s_src, s_dst, s_rows, s_wide.
bd_place ldb big_ox
        clra
        addb 2,x
        adca #0
        pshs b
        lsra
        rorb
        lsrb
        lsrb
        stb s_col
        puls a
        anda #6
        lsra
        ldb #3
        mul
        addb #4
        leay b,x
        lda ,y
        sta $fd80
        ldd 1,y
        std s_src
        ldd ,x
        sta s_wide
        stb s_h
        ldb 3,x
        sex
        addb big_oy
        adca #0
        tsta
        bmi bd_above
        stb s_rows
        lda #200
        suba s_rows
        bls bd_zero
        cmpa s_h
        bls bd_cut
        lda s_h
bd_cut  exg a,b
        stb s_rows
        bra bd_to
bd_zero clr s_rows
        rts
bd_above negb
        pshs b
        cmpb s_h
        bhs bd_hide
        lda s_wide
        mul
        pshs d
        addd s_src
        addd ,s
        addd ,s++
        std s_src
        ldb s_h
        subb ,s+
        stb s_rows
        clra
bd_to   ldb #40
        mul
        addb s_col
        adca #$80
        std s_dst
        rts
bd_hide leas 1,s
        bra bd_zero
* The boss is twelve bytes wide and the carrier eight.
bd_copy tst s_rows
        lbeq sr_ret
        ldx s_src
        ldu s_dst
        tst av_mask
        bne bd_blank
        lda s_wide
        cmpa #12
        beq bd_wide
bd_slim equ *
        ldd 0,x
        std 0,u
        ldd 2,x
        std 2,u
        ldd 4,x
        std 4,u
        ldd 6,x
        std 6,u
        leau $2000,u
        ldd 8,x
        std 0,u
        ldd 10,x
        std 2,u
        ldd 12,x
        std 4,u
        ldd 14,x
        std 6,u
        leau $2000,u
        ldd 16,x
        std 0,u
        ldd 18,x
        std 2,u
        ldd 20,x
        std 4,u
        ldd 22,x
        std 6,u
        leau -$3fd8,u
        leax 24,x
        lda s_rows
        anda #7
        bne bd_slimn
        lbsr vb_poll
bd_slimn dec s_rows
        lbne bd_slim
        lbra vb_poll
bd_wide equ *
        ldd 0,x
        std 0,u
        ldd 2,x
        std 2,u
        ldd 4,x
        std 4,u
        ldd 6,x
        std 6,u
        ldd 8,x
        std 8,u
        ldd 10,x
        std 10,u
        leau $2000,u
        ldd 12,x
        std 0,u
        ldd 14,x
        std 2,u
        ldd 16,x
        std 4,u
        ldd 18,x
        std 6,u
        ldd 20,x
        std 8,u
        ldd 22,x
        std 10,u
        leau $2000,u
        ldd 24,x
        std 0,u
        ldd 26,x
        std 2,u
        ldd 28,x
        std 4,u
        ldd 30,x
        std 6,u
        ldd 32,x
        std 8,u
        ldd 34,x
        std 10,u
        leau -$3fd8,u
        leax 36,x
        lda s_rows
        anda #7
        bne bd_widen
        lbsr vb_poll
bd_widen dec s_rows
        lbne bd_wide
        lbra vb_poll
bd_blank ldb s_wide
        clra
        stu s_dst
bd_zap  sta ,u
        sta $2000,u
        sta $4000,u
        leau 1,u
        decb
        bne bd_zap
        ldd s_dst
        addd #40
        tfr d,u
        dec s_rows
        bne bd_blank
        lbra vb_poll

* ---- Drawing the shots -----------------------------------------------
* Stars pass faster than the background, in the plane of the shots.
star_go ldu #stars
sg_next ldd 1,u
        pshs a
        lda #40
        mul
        addb ,u
        adca #$80
        tfr d,x
        puls a
        coma
        anda ,x
        sta ,x
        ldb 2,u
        addb 3,u
        cmpb #200
        blo sg_on
        lda #19
        lbsr rnd8
        adda #10
        sta ,u
        clrb
sg_on   stb 2,u
        lda #40
        mul
        addb ,u
        adca #$80
        tfr d,x
        lda 1,u
        ora ,x
        sta ,x
        leau 4,u
        cmpu #stars+64
        blo sg_next
        lbra vb_poll

* The player's shots: eight rows of a word in one plane.
pls_draw ldy #pls
pd_next ldu b_old,y
        beq pd_new
        ldd #0
        std -120,u
        std -80,u
        std -40,u
        std ,u
        std 40,u
        std 80,u
        std 120,u
        std 160,u
        std b_old,y
pd_new  lda ,y
        beq pd_skip
        deca
        ldb #64
        mul
        ldx #st_bolts
        leax d,x
        ldb b_x,y
        addb #43                ; left = x - 32 + 80 - 5
        pshs b
        andb #6
        aslb
        aslb
        aslb
        abx
        lda b_y,y
        suba #33
        ldb #40
        mul
        adda #$80
        tfr d,u
        puls b
        lsrb
        lsrb
        lsrb
        leau b,u
        stu b_old,y
        ldd ,x
        ora -120,u
        orb -119,u
        std -120,u
        ldd 2,x
        ora -80,u
        orb -79,u
        std -80,u
        ldd 4,x
        ora -40,u
        orb -39,u
        std -40,u
        ldd 6,x
        ora ,u
        orb 1,u
        std ,u
        ldd 8,x
        ora 40,u
        orb 41,u
        std 40,u
        ldd 10,x
        ora 80,u
        orb 81,u
        std 80,u
        ldd 12,x
        ora 120,u
        orb 121,u
        std 120,u
        ldd 14,x
        ora 160,u
        orb 161,u
        std 160,u
pd_skip leay b_size,y
        cmpy #pls_end
        blo pd_next
        lbra vb_poll

* Enemy shots: the outer plane is R or G, the core sets both.
* U is the outer plane, X the other. Each old picture is wiped with zeros
* just before its new one is drawn, so nothing is absent for long.
bul_draw ldy #bul
bd_next ldu b_old,y
        beq bw_new
        leax $2000,u
        cmpu #$c000
        blo bw_wipe
        leax -$2000,u
bw_wipe ldd #0
        std -80,u
        std -40,u
        std ,u
        std 40,u
        std 80,u
        std -40,x
        std ,x
        std 40,x
        std b_old,y
bw_new  lda ,y
        beq bw_skip
        deca
        anda #2
        ldb #64
        mul
        ldx #st_orbs
        leax d,x
        ldb b_x,y
        addb #46                ; left = x - 32 + 80 - 2
        pshs b
        andb #7
        aslb
        aslb
        aslb
        aslb
        abx
        lda b_y,y
        suba #32
        ldb #40
        mul
        adda #$a0
        tfr d,u
        puls b
        lsrb
        lsrb
        lsrb
        leau b,u
        pshs y
        leay $2000,u
        lda [,s]
        bita #1
        bne bw_red
        exg y,u
bw_red  ldd ,x
        ora -80,u
        orb -79,u
        std -80,u
        ldd 2,x
        ora -40,u
        orb -39,u
        std -40,u
        ldd 4,x
        ora ,u
        orb 1,u
        std ,u
        ldd 6,x
        ora 40,u
        orb 41,u
        std 40,u
        ldd 8,x
        ora 80,u
        orb 81,u
        std 80,u
        ldd 10,x
        ora -40,y
        orb -39,y
        std -40,y
        ldd 12,x
        ora ,y
        orb 1,y
        std ,y
        ldd 14,x
        ora 40,y
        orb 41,y
        std 40,y
        puls y
        stu b_old,y
bw_skip leay b_size,y
        tfr y,d
        bitb #$1c
        bne bw_quiet
        lbsr vb_poll
bw_quiet cmpy #bul_end
        blo bd_next
        lbra vb_poll

* ---- The laser -------------------------------------------------------
* 22 steps of warning, 45 of fire, 14 pixels wide.
lz_go   lda lz_t
        beq lz_ret
        inca
        cmpa #67
        blo lz_on
        clra
lz_on   sta lz_t
        ldd lz_x
        addd lz_v
        cmpa #42
        blo lz_stop
        cmpa #174
        bhi lz_stop
        std lz_x
        lda lz_t
        cmpa #22
        blo lz_ret
        lda lz_x
        suba ent+e_x
        bcc lz_1
        nega
lz_1    cmpa #7
        bhi lz_ret
        lda ent+e_y
        suba #32
        cmpa lz_top
        blo lz_ret
        lbra ship_hit
lz_stop clr lz_t
lz_ret  rts
* Three bytes a row in the plane of the player's shots, over whatever is
* there. It is wiped only when it ends or enters the next byte.
lz_draw ldx #0
        lda lz_t
        beq lz_place
        lda lz_top
        ldb #40
        mul
        adda #$80
        tfr d,x
        ldb lz_x
        addb #40                ; left = x - 32 + 80 - 8
        lsrb
        lsrb
        lsrb
        abx
lz_place ldu lz_old
        beq lz_new
        cmpx lz_old
        beq lz_new
        ldb lz_rows
        stb s_n
        ldd #0
lz_wipe std ,u
        sta 2,u
        leau 40,u
        dec s_n
        bne lz_wipe
        lbsr vb_poll
lz_new  stx lz_old
        lbeq lz_ret
        tfr x,u
        ldx #lz_thin
        lda lz_t
        cmpa #22
        blo lz_kind
        ldx #lz_full
lz_kind ldb lz_x
        andb #7
        lda #3
        mul
        abx
        lda #200
        suba lz_top
        sta lz_rows
        sta s_n
        lda 2,x
        sta s_h
        ldd ,x
        tfr d,x
lz_line stx ,u
        lda s_h
        sta 2,u
        leau 40,u
        dec s_n
        bne lz_line
        lbra vb_poll
lz_thin fcb 1,128,0,0,192,0,0,96,0,0,48,0,0,24,0,0,12,0,0,6,0,0,3,0
lz_full fcb 127,254,0,63,255,0,31,255,128,15,255,192,7,255,224,3,255,240,1,255,248,0,255,252

* ---- Panels and text -------------------------------------------------
* EDGES draws the two lines beside the play area.
st_edges tst av_active
        lbeq sr_ret
        lbsr av_map
        ldx #$8009
        ldb #200
eg_line lda #3
        sta ,x
        lda #192
        sta 20,x
        leax 40,x
        decb
        bne eg_line
        clr $fd93
        rts
av_back ldu #$7000
        clr $fd93
        rts
av_pos  tst av_active
        beq av_oob
        tst ,y
        bne av_oob
        tst 2,y
        bne av_oob
        cmpb 1,y
        blo av_oob
        cmpa 3,y
        blo av_oob
        lbsr av_map
        lda #40
        ldb 1,y
        mul
        addd 2,y
        addd #$8000
        tfr d,u
        leay 6,y
        andcc #$fe
        rts
av_oob  leay 6,y
        orcc #1
        rts
* color column row width height FILL, measured in bytes and lines
st_fill lbsr popd
        stb s_rows
        lbsr popd
        stb s_wide
        lbsr popd
        lda #40
        mul
        addd #$8000
        std s_dst
        lbsr popd
        addd s_dst
        std s_dst
        lbsr popd
        stb s_h
        tst av_active
        lbeq sr_ret
        tst s_wide
        lbeq sr_ret
        lbsr av_map
fl_row  ldx s_dst
        lda s_wide
        sta s_n
fl_byte lda s_h
        bsr fl_plane
        leax $2000,x
        bsr fl_plane
        leax $2000,x
        bsr fl_plane
        leax -$3fff,x
        dec s_n
        bne fl_byte
        ldd s_dst
        addd #40
        std s_dst
        dec s_rows
        bne fl_row
        clr $fd93
        rts
* Bit 0 of A gives the plane's byte.
fl_plane clrb
        lsra
        bcc fl_put
        comb
fl_put  stb ,x
        rts

* ---- Text and cells, as in STAR BREAKER's av.asm ---------------------
av_glyph lbsr four
        ldd 6,y
        subd #32
        cmpd #59
        bhs av_gbad
        lda #7
        mul
        addd #av_font
        pshs d
        ldd #$27c1
        bsr av_pos
        puls x
        bcs av_gexit
        ldb #7
av_grow lda ,x+
        pshs a
        lda -1,y
        bita #1
        beq av_nr
        lda ,s
        eora ,u
        sta ,u
av_nr   lda -1,y
        bita #2
        beq av_ng
        lda ,s
        eora $2000,u
        sta $2000,u
av_ng   lda -1,y
        bita #4
        beq av_gstep
        lda ,s
        eora $4000,u
        sta $4000,u
av_gstep leas 1,s
        leau 40,u
        decb
        bne av_grow
        leay 2,y
        bra av_back
av_gbad leay 6,y
av_gexit leay 2,y
        rts
av_label clr av_scale
        bra av_string
av_big  lda #1
        sta av_scale
av_string lbsr four
        ldd ,y++
        std av_rowno
        ldd ,y++
        std av_col
        ldd ,y++
        std av_color
        ldx ,y++
        stx av_text
        lbsr popd
        std av_len
        cmpx dictlo,u
        blo av_textbad
        addd av_text
        bcs av_textbad
        cmpd dhere,u
        bhi av_textbad
av_print ldx av_len
        beq av_textend
        leax -1,x
        stx av_len
        ldx av_text
        ldb ,x+
        stx av_text
        tst av_scale
        bne av_huge
        clra
        lbsr pushd
        ldd av_color
        lbsr pushd
        ldd av_col
        lbsr pushd
        ldd av_rowno
        lbsr pushd
        lbsr av_glyph
        inc av_col+1
        bra av_print
av_textbad lbra rangeerr
av_textend rts
* Expand a 5x7 glyph fourfold with a colored lower bevel.
av_huge subb #32
        cmpb #59
        bhs av_nextbig
        tst av_active
        beq av_nextbig
        ldx av_col
        cmpx #37
        bhi av_nextbig
        ldx av_rowno
        cmpx #172
        bhi av_nextbig
        lda #7
        mul
        addd #av_font
        pshs u,y,d
        lbsr av_map
        lda #40
        ldb av_rowno+1
        mul
        addd av_col
        addd #$8000
        tfr d,u
        puls x
        ldy #7
av_bigrow lda ,x+
        lsla
        sta av_mask
        ldb #3
av_bigbyte clra
        lsl av_mask
        bcc av_half
        lda #$f0
av_half lsl av_mask
        bcc av_full
        ora #15
av_full pshs d
        ldb av_color+1
        cmpy #3
        bhi av_high
        ldb #5
av_high bsr av_paint
        leau 40,u
        bsr av_paint
        leau 40,u
        bsr av_paint
        leau 40,u
        ldb #1
        bsr av_paint
        leau -119,u
        puls d
        decb
        bne av_bigbyte
        leau 157,u
        leay -1,y
        bne av_bigrow
        clr $fd93
        puls y,u
av_nextbig lda av_col+1
        adda #3
        sta av_col+1
        bra av_print
av_paint pshs b
        bsr av_ink
        bsr av_ink
        bsr av_ink
        leau $a000,u
        puls b,pc
av_ink  lsrb
        bcc av_dry
        sta ,u
av_dry  leau $2000,u
        rts
* unsigned value, color, column, row: fixed five digits
av_num  lbsr four
        ldd ,y++
        std av_rowno
        ldd ,y++
        std av_col
        ldd ,y++
        std av_color
        ldd ,y++
        ldx #av_div
av_digit clr av_count
av_sub  cmpd ,x
        blo av_emit
        subd ,x
        inc av_count
        bra av_sub
av_emit pshs x,d
        clra
        ldb av_count
        addb #48
        lbsr pushd
        ldd av_color
        lbsr pushd
        ldd av_col
        lbsr pushd
        ldd av_rowno
        lbsr pushd
        lbsr av_glyph
        inc av_col+1
        puls x,d
        leax 2,x
        cmpx #av_div+10
        blo av_digit
        rts
av_div fdb 10000,1000,100,10,1
* Every access to a cell also looks at the clock, for the Forth part of a step.
av_reg  lbsr vb_poll
        lbsr popd
        cmpd #64
        lbhs rangeerr
        aslb
        ldx #cells
        abx
        rts
av_get  bsr av_reg
        ldd ,x
        lbra pushd
av_put  bsr av_reg
        lbsr popd
        std ,x
        rts
av_add  bsr av_reg
        lbsr popd
        addd ,x
        std ,x
        rts
* length address index -> byte. Validate the complete string.
av_beat lbsr three
        ldd ,y++
        cmpd 2,y
        lbhs rangeerr
        ldx ,y++
        cmpx dictlo,u
        lblo rangeerr
        leax d,x
        ldd ,y++
        addd -4,y
        lbcs rangeerr
        cmpd dhere,u
        lbhi rangeerr
        clra
        ldb ,x
        lbra pushd
av_poll lbsr fm_ready
        tstb
        beq av_none
        lbsr fm_key
av_none clra
        lbra pushd
        include storm.inc
