# Shared diff column gap and native scrollbars

VM job `4ccb138e` used source `4faaae3079786e4e556c31b4d71f11a74ba55bbb`.
The new side-by-side columns remove the three-DIP offset in the right gutter.
Six pairs measured zero diagnostic rows in Unified, two per theme in Fold,
and three per theme in Side by side. The open rows were the fold disclosure
and scrollbar anchors. Whole-frame changed pixels in Side by side fell to
23.68–23.94%.
