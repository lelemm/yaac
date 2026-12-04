# Provider Add keyboard proof

Job 2c31154ca72f42839ff63a917cdf9d1e passed 13 keys in each theme inside the dedicated demo. The probe verified the dedicated window's HWND and process ID before sending keys. The focus and visibility assertions cover first focus on Kind, its nested menu, escape and opener return, forward traversal to Harness home, reverse traversal to Socket, and removal of Harness home when selecting the demo kind without configurable home. The probe did not submit a provider instance.
