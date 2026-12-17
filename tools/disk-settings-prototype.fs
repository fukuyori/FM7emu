\ Read-only prototype; does not launch or alter the product UI. MIT.
INCLUDE prototypes/disk-settings.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
: RUN-PROTOTYPE ( -- ) PROTO-INIT 0 PROTO-SHOW PROTO-LOOP ;
: CHECK-PROTOTYPE ( -- )
 ['] RUN-PROTOTYPE CATCH >R ['] PROTO-CLEANUP CATCH
 R> DUP IF NIP ELSE DROP THEN ?DUP IF ." Prototype error: " . CR TRUE ABORT" prototype stopped" THEN ;
CHECK-PROTOTYPE
BYE
