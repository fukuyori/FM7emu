\ Exact native-frame availability and immutable pre-write samples. MIT.
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
VARIABLE NT-SEEN VARIABLE NT-CHECKS VARIABLE NT-HELD
: NT-SINK ( address frames -- ) NT-SEEN +! DROP ;
: NT-RESET ( -- )
 TRUE FM-CARD-PRESENT ! FM7-POWER ['] NT-SINK IS SYNTH-SINK 0 NT-SEEN ! ;
: NT-AT { cpu | base-count card-count -- }
 cpu CYCLES ! cpu SYNTH-TO SYNTH-FLUSH
 cpu 48000 2000000 */ TO base-count
 cpu FM-CARD-HZ 2000000 */ 48000 FM-CARD-HZ */ TO card-count
 T{ SYNTH-INDEX @ NC-PRODUCED @ NC-CONSUMED @ NT-SEEN @
  NS-COUNT @ NC-COUNT @
  -> base-count card-count card-count card-count base-count card-count - 0 }T
 1 NT-CHECKS +! ;
: NT-DENSE ( -- ) 1000 0 DO I NT-AT LOOP ;
: NT-IRREGULAR { | cpu -- }
 1000 TO cpu
 2000 0 DO cpu 1+ I 997 * 1009 MOD + TO cpu cpu NT-AT LOOP ;
: NT-W ( value reg -- )
 $FD16 FM-CARD-WRITE 3 $FD15 FM-CARD-WRITE
 $FD16 FM-CARD-WRITE 2 $FD15 FM-CARD-WRITE ;
NT-RESET NT-DENSE NT-IRREGULAR 2000000 NT-AT
T{ NT-SEEN @ NS-COUNT @ -> 48000 0 }T
\ The first PCM frame needs chip tick26, not the CPU sample's floor at41.
NT-RESET 41 NT-AT 42 NT-AT
T{ NT-SEEN @ NS-COUNT @ -> 0 1 }T
43 NT-AT T{ NT-SEEN @ NS-COUNT @ -> 1 0 }T
\ Native samples already generated at the bus-write tick stay unchanged.
NT-RESET $3F 7 NT-W 15 8 NT-W 43 FM-CARD-TO
FM-CARD-SSG-SAMPLE NT-HELD !
T{ NT-HELD @ 0> NC-PRODUCED @ -> TRUE 1 }T
0 8 NT-W
T{ FM-CARD-SSG-SAMPLE NC-PRODUCED @ -> NT-HELD @ 1 }T
100 FM-CARD-TO
\ MED uses the 4:3 SSG resampler at prescale6. The tick26 output holds
\ the pre-write level; the tick52 output uses the zero written at tick26.
T{ NC-POP DROP NC-POP DROP -> NT-HELD @ 0 }T
200 FM-CARD-TO
T{ FM-CARD-SSG-SAMPLE -> 0 }T
FM-CARD-CLOSE
." availability-cases=" NT-CHECKS @ . CR
T{ DEPTH -> 0 }T
CHECK-DONE
