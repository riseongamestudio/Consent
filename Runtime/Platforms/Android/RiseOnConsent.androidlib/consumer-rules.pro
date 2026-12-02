# Unity reaches these Java members and proxy callbacks by name through JNI.
-keep class com.riseon.consent.Ump { public static *; }
-keep interface com.riseon.consent.Ump$Listener { *; }
-keep class com.riseon.consent.Notice { public static *; }
-keep interface com.riseon.consent.Notice$Listener { *; }
