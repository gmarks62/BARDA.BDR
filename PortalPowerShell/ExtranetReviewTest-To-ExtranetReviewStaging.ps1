cd D:\Development_New\HHS\Repo\BARDA.BDR

pac auth create -u https://bardasprinttest.crm9.dynamics.com/
pac pages download --path Portal -id c87ca4ab-bc73-4f11-8dfd-f704f012df91 --overwrite --modelVersion 2

pac auth create -u https://bardastaging.crm9.dynamics.com
pac pages upload --path Portal/external-reviewer-portal --modelVersion 2