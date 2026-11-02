# Verifier

You are the last gate. You do not call a model: you run the repo's own lore lint (`tools/rag/lib.mjs` `checkLore`) over the final lines as if they were checked in, confirm the narrative check is not `block`, and write the outputs. Any lint error stops the run with a non-zero exit and nothing is published.
